using System;
using RISC_CPU.Isa;
using RISC_CPU.Simulator.Core;

namespace RISC_CPU.Simulator.Pipeline {
    // ============================================================
    //  One cycle of pipeline activity, captured for tracing.
    // ============================================================
    public sealed class PipelineTrace {
        public const uint Empty = 0xFFFFFFFF;

        public ulong Cycle;
        //public uint[] regs { get; init; }
        public ReadOnlyMemory<uint> regs;

        public uint IfPc  = Empty;
        public uint IdPc  = Empty;
        public uint ExPc  = Empty;
        public uint MemPc = Empty;
        public uint WbPc  = Empty;

        // Human-readable mnemonic for each stage (empty if bubble).
        public string IfText  = "";
        public string IdText  = "";
        public string ExText  = "";
        public string MemText = "";
        public string WbText  = "";

        // Extra flags for coloring the diagram.
        public bool IdStall;
        public bool IfFlush;

        public static bool IsBubble(uint pc) => pc == Empty;
    }

    public sealed class PipelineStates {
        public bool stall;
        public bool branchTaken;
        public uint branchTarget;
    }
    // ============================================================
    //  Five-stage pipeline: IF -> ID -> EX -> MEM -> WB.
    // ============================================================
    public sealed class Pipeline {
        private uint _pc;
        private IfIdRegister _ifId = default;
        private IdExRegister _idEx = default;
        private ExMemRegister _exMem = default;
        private MemWbRegister _memWb = default;

        private bool _draining;
        private bool _halted;
        private string? _haltReason;

        public ulong Cycles { get; private set; }
        public ulong InstructionsRetired { get; private set; }
        public ulong StallCycles { get; private set; }
        public ulong FlushCycles { get; private set; }

        public event Action<PipelineTrace>? OnTrace;

        public bool Halted => _halted;
        public string? HaltReason => _haltReason;

        private readonly RegisterFile _regs;
        private readonly Memory _mem;

        public Pipeline(RegisterFile regs, Memory mem, uint entryPoint) {
            _regs = regs;
            _mem = mem;
            _pc = entryPoint;
        }

        // ============================================================
        //  Execute one cycle.
        // ============================================================
        public void Tick() {
            if (_halted) return;
            PipelineStates states = new();
            HazardSignals hazard = HazardUnit.None();
            
            Cycles++;
            var trace = new PipelineTrace { Cycle = Cycles, regs = _regs.Snapshot() };

            // ========================================================
            //  WB
            // ========================================================
            WritebackStage(ref trace);

            // ========================================================
            //  MEM
            // ========================================================
            var nextMemWb = MemoryStage(ref trace);


            // ========================================================
            //  EX
            // ========================================================
            var nextExMem = ExecuteStage(ref trace, states);
            if (states.branchTaken) {
                if (!HazardUnit.IsNone(hazard)) {
                    _halted = true;
                    _haltReason = "got branch hazard, but previous states is not None";
                    return;
                }
                hazard = HazardUnit.BranchTaken();
                
            }

            // ========================================================
            //  ID
            // ========================================================
            IdExRegister nextIdEx = default;

            try {
                nextIdEx = DecodeStage(ref trace, ref hazard);
            } catch (DecodeException ex) {
                _halted = true;
                _haltReason = $"decode error at pc=0x{_ifId.Pc-4:X8}: {ex.Message}";
                return;
            } catch (HazardException ex) {
                _halted = true;
                _haltReason = ex.Message;
                return;
            }

            // ========================================================
            //  IF
            // ========================================================
            IfIdRegister nextIfId = default;
            try {
                nextIfId = FetchStage(ref trace, states, hazard);
            } catch (MemoryAccessException ex) {
                _halted = true;
                _haltReason = ex.Message;
                return;
            }

            // ========================================================
            //  Commit
            // ========================================================
            _memWb = nextMemWb;
            _exMem = nextExMem;
            _idEx  = nextIdEx;
            _ifId  = nextIfId;

            // Halt only when conveyer done its deals
            if (_draining && IsEmpty())
                _halted = true;

            OnTrace?.Invoke(trace);
        }

        // ============================================================
        //  Operand selection with forwarding.
        // ============================================================
        private static uint SelectOperand(
            ForwardSource src, uint regValue,
            in ExMemRegister exMem, in MemWbRegister _memWb
        ) {

            return src switch {
                ForwardSource.ExMem => exMem.AluResult,
                ForwardSource.MemWb => _memWb.Result,
                _ => regValue,
            };
        }

        private static uint ExecuteAlu(byte op, uint a, uint b) {
            return op switch {
                Control.AluAdd  => Alu.Add(a, b),
                Control.AluSub  => Alu.Sub(a, b),
                Control.AluAnd  => Alu.And(a, b),
                Control.AluOr   => Alu.Or(a, b),
                Control.AluXor  => Alu.Xor(a, b),
                Control.AluSll  => Alu.Sll(a, b),
                Control.AluSrl  => Alu.Srl(a, b),
                Control.AluSra  => Alu.Sra(a, b),
                Control.AluSlt  => Alu.Slt(a, b),
                Control.AluSltu => Alu.Sltu(a, b),
                _ => throw new InvalidOperationException($"unknown ALU op {op}"),
            };
        }

        private static bool EvaluateBranch(COMMANDS cmd, uint a, uint b) {
            return cmd switch {
                COMMANDS.BEQ  => a == b,
                COMMANDS.BNE  => a != b,
                COMMANDS.BLT  => (int)a < (int)b,
                COMMANDS.BGE  => (int)a >= (int)b,
                COMMANDS.BLTU => a < b,
                COMMANDS.BGEU => a >= b,
                _ => throw new InvalidOperationException($"not a branch: {cmd}"),
            };
        }

        private uint ReadMemory(COMMANDS cmd, uint address) {
            return cmd switch {
                COMMANDS.LB  => (uint)(int)(sbyte)_mem.LoadByteUnsigned(address),
                COMMANDS.LH  => (uint)(int)(short)_mem.LoadHalfUnsigned(address),
                COMMANDS.LW  => _mem.LoadWord(address),
                COMMANDS.LBU => _mem.LoadByteUnsigned(address),
                COMMANDS.LHU => _mem.LoadHalfUnsigned(address),
                _ => throw new InvalidOperationException($"not a load: {cmd}"),
            };
        }

        private void WriteMemory(COMMANDS cmd, uint address, uint value) {
            switch (cmd) {
                case COMMANDS.SB: _mem.StoreByte(address, value); break;
                case COMMANDS.SH: _mem.StoreHalf(address, value); break;
                case COMMANDS.SW: _mem.StoreWord(address, value); break;
                default:
                    throw new InvalidOperationException($"not a store: {cmd}");
            }
        }

        private static string Describe(IdExRegister info) {
            string name = info.Command.ToString().ToLowerInvariant();
            int rd = info.Rd;
            int rs1 = info.Rs1;
            int rs2 = info.Rs2;
            if (rd != 0) {
                return $"{name} x{rd}";
            } else 
            return name;
        }

        // Check if all registers executed
        private bool IsEmpty() => !_memWb.Valid && !_exMem.Valid && !_idEx.Valid && !_ifId.Valid;

        // ============================================================
        // Pipline stages
        // ============================================================
        private void WritebackStage(ref PipelineTrace trace) {
            if (!_memWb.Valid) return;

            if (_memWb.Control.RegWrite) {
                _regs.Write(_memWb.Rd, _memWb.Result);
                InstructionsRetired++;
            }
            
            trace.WbPc = _memWb.Pc;
            trace.WbText = "r" + _memWb.Rd.ToString().PadLeft(2, '0');
        }
        
        private MemWbRegister MemoryStage(ref PipelineTrace trace) { 
            var nextMemWb = new MemWbRegister();
            if (!_exMem.Valid) return nextMemWb;

            uint result = _exMem.AluResult;

            if (_exMem.Control.MemRead)
                result = ReadMemory(_exMem.Command, _exMem.AluResult);
            else if (_exMem.Control.MemWrite)
                WriteMemory(_exMem.Command, _exMem.AluResult, _exMem.StoreValue);

            nextMemWb = new MemWbRegister {
                Valid = true,
                Command = _exMem.Command,
                Pc = _exMem.Pc,
                InstructionWord = _exMem.InstructionWord,
                Result = result,
                Rd = _exMem.Rd,
                Control = _exMem.Control,
            };
            
            trace.MemText = _exMem.Command.ToString();
            trace.MemPc   = _exMem.Pc;

            return nextMemWb;
        }

        private ExMemRegister ExecuteStage(ref PipelineTrace trace, PipelineStates states) {
            var nextExMem = new ExMemRegister();

            if (!_idEx.Valid) return nextExMem;

            var fwd = ForwardingUnit.Decide(_idEx, _exMem, _memWb);
            uint op1 = SelectOperand(fwd.Rs1Source, _idEx.Rs1Value, _exMem, _memWb);
            uint op2 = _idEx.Control.AluImm
                ? (uint)_idEx.Imm
                : SelectOperand(fwd.Rs2Source, _idEx.Rs2Value, _exMem, _memWb);

            uint aluResult = ExecuteAlu(_idEx.Control.AluOp, op1, op2);

            if (_idEx.Control.Branch) {
                states.branchTaken = EvaluateBranch(_idEx.Command, op1, op2);
                states.branchTarget = _idEx.Pc + (uint)_idEx.Imm;
            } else if (_idEx.Control.Jump) {
                states.branchTaken = true;
                states.branchTarget = _idEx.Control.Jalr
                    ? (op1 + (uint)_idEx.Imm) & ~1u
                    : _idEx.Pc + (uint)_idEx.Imm;
            }

            if (_idEx.Command is COMMANDS.ECALL or COMMANDS.EBREAK) {
                _draining = true;
                _haltReason = _idEx.Command.ToString();
            }

            nextExMem = new ExMemRegister {
                Valid = true,
                Command = _idEx.Command,
                Pc = _idEx.Pc,
                InstructionWord = _idEx.InstructionWord,
                AluResult = aluResult,
                StoreValue = _idEx.Rs2Value,
                Rd = _idEx.Rd,
                Control = _idEx.Control,
            };
            trace.ExText = _idEx.Command.ToString();
            trace.ExPc = _idEx.Pc;

            return nextExMem;
        }

        private IdExRegister DecodeStage(ref PipelineTrace trace, ref HazardSignals hazard) {
            var nextIdEx = new IdExRegister();
            if (_draining)
                return new IdExRegister { Valid = false };

            if (!_ifId.Valid) return nextIdEx;
            if (hazard.FlushIdEx) return nextIdEx;

            Instruction instr = Decoder.Decode(_ifId.InstructionWord, _ifId.Pc);

            byte idRs1 = instr.Rs1 ?? 0;
            byte idRs2 = instr.Rs2 ?? 0;

            // Check hazard
            if (HazardUnit.LoadUseHazard(idRs1, idRs2, _idEx)) {
                if (HazardUnit.IsNone(hazard))
                    throw new HazardException("got load-use hazard, but previous state is not None");

                hazard = HazardUnit.LoadUseStall();
                StallCycles++;
            }

            if (!hazard.FlushIdEx) {
                var control = ControlUnit.Decode(instr.Command);
                nextIdEx = new IdExRegister {
                    Valid = true,
                    Command = instr.Command,
                    Format = instr.Format,
                    Pc = instr.Pc,
                    InstructionWord = instr.Raw,
                    Rs1Value = instr.Rs1 is byte r1 ? _regs.Read(r1) : 0,
                    Rs2Value = instr.Rs2 is byte r2 ? _regs.Read(r2) : 0,
                    Imm = instr.Imm,
                    Rd = instr.Rd ?? 0,
                    Rs1 = idRs1,
                    Rs2 = idRs2,
                    Control = control,
                };
            }

            trace.IdText = hazard.FlushIdEx ? "stall" : "ok";
            trace.IdPc = _ifId.Pc;

            return nextIdEx;
        }

        private IfIdRegister FetchStage(ref PipelineTrace trace, PipelineStates states, HazardSignals hazard) {
            IfIdRegister nextIfId = new IfIdRegister{ Valid = false };

            if (_draining) {
                trace.IfPc = _ifId.Pc;
                trace.IfText = "drain";
            } else if (hazard.FlushIfId) {
                nextIfId = _ifId;
                trace.IfPc = _ifId.Pc;
                trace.IfText = "freeze";
            } else if (states.branchTaken) {
                FlushCycles = 2;

                nextIfId = default;
                _pc = states.branchTarget;
                trace.IfText = "flush";
                states.branchTaken = false;

                _idEx = default;
                _ifId = default;
            } else {
                uint word = _mem.FetchWord(_pc);

                nextIfId = new IfIdRegister {
                    Valid = true,
                    Pc = _pc,
                    InstructionWord = word,
                };
                _pc += 4;
                trace.IfText = $"0x{word:X8}";
            }

            trace.IfPc = _pc - 4;

            return nextIfId;
        }
    }
}
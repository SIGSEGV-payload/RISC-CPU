using RISC_CPU.Isa;

namespace RISC_CPU.Simulator.Core {
    // ============================================================
    //  Per-instruction control signals. Computed once in ID and
    //  carried through the pipeline registers.
    // ============================================================
    public readonly record struct Control {
        public bool RegWrite { get; init; }
        public bool MemRead  { get; init; }
        public bool MemWrite { get; init; }
        public bool MemToReg { get; init; }
        public bool AluImm   { get; init; }
        public bool Branch   { get; init; }
        public bool Jump     { get; init; }
        public bool Jalr     { get; init; }
        public byte AluOp    { get; init; }

        public const byte AluAdd  = 0;
        public const byte AluSub  = 1;
        public const byte AluAnd  = 2;
        public const byte AluOr   = 3;
        public const byte AluXor  = 4;
        public const byte AluSll  = 5;
        public const byte AluSrl  = 6;
        public const byte AluSra  = 7;
        public const byte AluSlt  = 8;
        public const byte AluSltu = 9;
    }

    public static class ControlUnit {
        public static Control Decode(COMMANDS cmd) => cmd switch {
            COMMANDS.ADD  => New(regWrite: true, aluOp: Control.AluAdd),
            COMMANDS.SUB  => New(regWrite: true, aluOp: Control.AluSub),
            COMMANDS.AND  => New(regWrite: true, aluOp: Control.AluAnd),
            COMMANDS.OR   => New(regWrite: true, aluOp: Control.AluOr),
            COMMANDS.XOR  => New(regWrite: true, aluOp: Control.AluXor),
            COMMANDS.SLL  => New(regWrite: true, aluOp: Control.AluSll),
            COMMANDS.SRL  => New(regWrite: true, aluOp: Control.AluSrl),
            COMMANDS.SRA  => New(regWrite: true, aluOp: Control.AluSra),
            COMMANDS.SLT  => New(regWrite: true, aluOp: Control.AluSlt),
            COMMANDS.SLTU => New(regWrite: true, aluOp: Control.AluSltu),

            COMMANDS.ADDI  => New(regWrite: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.ANDI  => New(regWrite: true, aluImm: true, aluOp: Control.AluAnd),
            COMMANDS.ORI   => New(regWrite: true, aluImm: true, aluOp: Control.AluOr),
            COMMANDS.XORI  => New(regWrite: true, aluImm: true, aluOp: Control.AluXor),
            COMMANDS.SLTI  => New(regWrite: true, aluImm: true, aluOp: Control.AluSlt),
            COMMANDS.SLTIU => New(regWrite: true, aluImm: true, aluOp: Control.AluSltu),
            COMMANDS.SLLI  => New(regWrite: true, aluImm: true, aluOp: Control.AluSll),
            COMMANDS.SRLI  => New(regWrite: true, aluImm: true, aluOp: Control.AluSrl),
            COMMANDS.SRAI  => New(regWrite: true, aluImm: true, aluOp: Control.AluSra),

            COMMANDS.LUI   => New(regWrite: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.AUIPC => New(regWrite: true, aluImm: true, aluOp: Control.AluAdd),

            COMMANDS.LB  => New(regWrite: true, memRead: true, memToReg: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.LH  => New(regWrite: true, memRead: true, memToReg: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.LW  => New(regWrite: true, memRead: true, memToReg: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.LBU => New(regWrite: true, memRead: true, memToReg: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.LHU => New(regWrite: true, memRead: true, memToReg: true, aluImm: true, aluOp: Control.AluAdd),

            COMMANDS.SB => New(memWrite: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.SH => New(memWrite: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.SW => New(memWrite: true, aluImm: true, aluOp: Control.AluAdd),

            COMMANDS.BEQ  => New(branch: true, aluOp: Control.AluSub),
            COMMANDS.BNE  => New(branch: true, aluOp: Control.AluSub),
            COMMANDS.BLT  => New(branch: true, aluOp: Control.AluSlt),
            COMMANDS.BGE  => New(branch: true, aluOp: Control.AluSlt),
            COMMANDS.BLTU => New(branch: true, aluOp: Control.AluSltu),
            COMMANDS.BGEU => New(branch: true, aluOp: Control.AluSltu),

            COMMANDS.JAL  => New(regWrite: true, jump: true, aluImm: true, aluOp: Control.AluAdd),
            COMMANDS.JALR => New(regWrite: true, jump: true, jalr: true, aluImm: true, aluOp: Control.AluAdd),

            COMMANDS.ECALL  => New(),
            COMMANDS.EBREAK => New(),

            _ => New(),
        };

        private static Control New(
            bool regWrite = false, bool memRead = false, bool memWrite = false,
            bool memToReg = false, bool aluImm = false, bool branch = false,
            bool jump = false, bool jalr = false, byte aluOp = Control.AluAdd
        ) {
            return new Control {
                RegWrite = regWrite,
                MemRead = memRead,
                MemWrite = memWrite,
                MemToReg = memToReg,
                AluImm = aluImm,
                Branch = branch,
                Jump = jump,
                Jalr = jalr,
                AluOp = aluOp,
            };
        }
    }
}
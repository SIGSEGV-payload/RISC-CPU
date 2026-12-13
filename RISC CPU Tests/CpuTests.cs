using RISC_CPU.Assembler;
using RISC_CPU.Simulator;
using RISC_CPU.Simulator.Core;
using RISC_CPU.Simulator.Pipeline;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace RISC_CPU_Tests {
    public class CpuTests {

        [Fact]
        public void SimpleAdd_ComputesInRegister() {
            var program = new Assembler().Assemble(@"
                .text
                _start:
                    addi a0, zero, 7
                    addi a1, zero, 35
                    add  a0, a0, a1
                    ecall
            ");

            var cpu = Cpu.FromProgram(program);
            cpu.Run(1000);

            Assert.True(cpu.Halted);
            Assert.Equal(42u, cpu.Registers.Read(10)); // a0
        }

        [Fact]
        public void SimpleAddSub_ComputesInRegister() {
            var program = new Assembler().Assemble(@"
                .text
                _start:
                    addi r2, zero, 5
                    addi r3, zero, 8
                    addi r4, zero, 11
                    addi r5, zero, 18
                    addi r7, zero, 18

                    add r1, r2, r3    # в MEM, результат готов, Rd=x1
                    sub r1, r4, r5    # в EX, Rd=x1, ещё не готов
                    add r6, r1, r7    # в ID, читает x1
                    ecall
            ");

            var cpu = Cpu.FromProgram(program);
            cpu.Run(1000);

            Assert.True(cpu.Halted);
            Assert.Equal(unchecked((uint)(11 - 18)), cpu.Registers.Read(1)); // r1
            Assert.Equal(11u, cpu.Registers.Read(6)); // r6
        }

        [Fact]
        public void SimpleBranch_ComputesInRegister() {
            var program = new Assembler().Assemble(@"
                .text
                _start:
                    addi a0, a0, 0x7F0
                    addi a1, a1, 0x7F0
                    addi a2, a2, -0x7F0

                    beq a0, a1, _skip
                    srli a1, a1, 8 # Does not executes
                    slli a1, a1, 8

                _skip:
                    srli a0, a0, 4
                    ecall
            ");

            var cpu = Cpu.FromProgram(program);
            cpu.Run(1000);

            Assert.True(cpu.Halted);
            Assert.Equal(0x7Fu, cpu.Registers.Read(10)); // a0
            Assert.Equal(0x7F0u, cpu.Registers.Read(11));  // a1
        }

        [Fact]
        public void SimpleLoop_ComputesInRegister() {
            var program = new Assembler().Assemble(@"
                .text
                _start:
                    addi r10, r10, 5
                    xor a1, a1, a1
                _loop:
                    add a1, a1, a0
                    addi r10, r10, -1
                    bne r10, zero, _loop

                    ecall
            ");

            var cpu = Cpu.FromProgram(program);
            cpu.Run(1000);

            Assert.True(cpu.Halted);
            Assert.Equal(0u, cpu.Registers.Read(10)); // r10
            Assert.Equal(15u, cpu.Registers.Read(11));  // a1
        }

        [Fact]
        public void MemoryOperations() {
            var program = new Assembler().Assemble(@"
                .text
                _start:
                    lui r9, my_byte
                    addi r9, r9, my_byte
                    lb a0, 0(r9)
                    lh a1, 1(r9)
                    lw a2, 3(r9)

                    lui r8, my_dest1
                    addi r8, r8, my_dest1
                    sw a2, 0(r8)


                    lui r9, my_test
                    addi r9, r9, my_test
                    lb a0, 0(r9)
                    lh a1, 0(r9)
                    lw a2, 0(r9)

                    lui r8, my_dest2
                    addi r8, r8, my_dest2
                    sw a2, 0(r8)

                    ecall
                .data
                    my_byte:
                        .byte 0x1B
                    my_half:
                        .half 0x1B2B # 2 bytes
                    my_word:
                        .word 0x1B2B3B4B # 4 bytes
                    .align 4 # align 2^4 = 16 bytes
                    my_test:
                        .byte 0x1C, 0x2C, 0x3C, 0x4C
                    my_dest1: .space 4
                    my_dest2: .space 4
            ");

            var cpu = Cpu.FromProgram(program);
            cpu.Run(1000);

            Assert.True(cpu.Halted);
            uint myDest1Offset = program.Symbols.Get("my_dest1", 0).Offset + program.DataBase;
            uint myDest2Offset = program.Symbols.Get("my_dest2", 0).Offset + program.DataBase;

            uint myDest1Value;
            uint myDest2Value;

            myDest1Value = cpu.Memory.FetchWord(myDest1Offset);
            myDest2Value = cpu.Memory.FetchWord(myDest2Offset);

            Assert.Equal(0x1B2B3B4Bu, myDest1Value);
            Assert.Equal(0x4C3C2C1Cu, myDest2Value);
        }
    }

    public class PipelineRegressionTests {
        private const int MemorySize = 256;
        private const uint DataAddress = 128;
        private const uint Ebreak = 0x00100073;

        private static uint EncodeI(
            int opcode, int rd, int funct3, int rs1, int imm) {
            return ((uint)imm & 0xFFF) << 20
                 | (uint)rs1 << 15
                 | (uint)funct3 << 12
                 | (uint)rd << 7
                 | (uint)opcode;
        }

        private static uint EncodeR(
            int rd, int funct3, int rs1, int rs2,
            int funct7 = 0) {
            return (uint)funct7 << 25
                 | (uint)rs2 << 20
                 | (uint)rs1 << 15
                 | (uint)funct3 << 12
                 | (uint)rd << 7
                 | 0x33u;
        }

        private static uint EncodeS(
            int funct3, int rs1, int rs2, int imm) {
            uint value = (uint)imm & 0xFFF;

            return ((value >> 5) & 0x7F) << 25
                 | (uint)rs2 << 20
                 | (uint)rs1 << 15
                 | (uint)funct3 << 12
                 | (value & 0x1F) << 7
                 | 0x23u;
        }

        private static uint EncodeB(
            int funct3, int rs1, int rs2, int imm) {
            uint value = (uint)imm & 0x1FFF;

            return ((value >> 12) & 1) << 31
                 | ((value >> 5) & 0x3F) << 25
                 | (uint)rs2 << 20
                 | (uint)rs1 << 15
                 | (uint)funct3 << 12
                 | ((value >> 1) & 0xF) << 8
                 | ((value >> 11) & 1) << 7
                 | 0x63u;
        }

        private static (Pipeline cpu, RegisterFile regs, Memory mem) CreateCpu(params uint[] instructions) {
            var mem = new Memory(MemorySize);
            var regs = new RegisterFile();

            byte[] image = new byte[instructions.Length * 4];

            for (int i = 0; i < instructions.Length; i++) {
                BinaryPrimitives.WriteUInt32LittleEndian(
                    image.AsSpan(i * 4, 4),
                    instructions[i]);
            }

            mem.Load(0, image);

            var cpu = new Pipeline(regs, mem, 0);

            return (cpu, regs, mem);
        }

        private static void Run(Pipeline cpu) {
            const int maxCycles = 200;

            for (int i = 0; i < maxCycles && !cpu.Halted; i++)
                cpu.Tick();

            Assert.True(
                cpu.Halted,
                $"Processor did not halt. Reason: {cpu.HaltReason}");
        }

        // ---------------------------------------------------------
        // 1. LOAD-USE HAZARD
        // ---------------------------------------------------------

        [Fact]
        public void LoadUseHazard_ShouldInsertOneStall() {
            var (cpu, regs, mem) = CreateCpu(
                EncodeI(0x13, 1, 0, 0, (int)DataAddress), // addi x1,x0,128
                EncodeI(0x03, 2, 2, 1, 0),                // lw x2,0(x1)
                EncodeI(0x13, 3, 0, 2, 1),                // addi x3,x2,1
                Ebreak
            );

            mem.StoreWord(DataAddress, 41);

            Run(cpu);

            Assert.Equal(42u, regs.Read(3));
            Assert.Equal(1UL, cpu.StallCycles);
        }

        // ---------------------------------------------------------
        // 2. EX/MEM AND MEM/WB FORWARDING
        // ---------------------------------------------------------

        [Fact]
        public void AluForwarding_ShouldUseLatestRegisterValues() {
            var (cpu, regs, _) = CreateCpu(
                EncodeI(0x13, 1, 0, 0, 5), // addi x1,x0,5
                EncodeI(0x13, 2, 0, 1, 7), // addi x2,x1,7
                EncodeR(3, 0, 1, 2),       // add x3,x1,x2
                Ebreak
            );

            Run(cpu);

            Assert.Equal(5u, regs.Read(1));
            Assert.Equal(12u, regs.Read(2));
            Assert.Equal(17u, regs.Read(3));
        }

        // ---------------------------------------------------------
        // 3. STORE DATA FORWARDING
        // ---------------------------------------------------------

        [Fact]
        public void StoreForwarding_ShouldWriteLatestValueToMemory() {
            var (cpu, regs, mem) = CreateCpu(
                EncodeI(0x13, 1, 0, 0, (int)DataAddress),
                EncodeI(0x13, 2, 0, 0, 0x55),
                EncodeS(2, 1, 2, 0),       // sw x2,0(x1)
                EncodeI(0x03, 3, 2, 1, 0), // lw x3,0(x1)
                Ebreak
            );

            Run(cpu);

            Assert.Equal(0x55u, mem.LoadWord(DataAddress));
            Assert.Equal(0x55u, regs.Read(3));
        }

        // ---------------------------------------------------------
        // 4. TAKEN BRANCH
        // ---------------------------------------------------------

        [Fact]
        public void TakenBranch_ShouldFlushWrongPathInstructions() {
            var (cpu, regs, _) = CreateCpu(
                EncodeI(0x13, 1, 0, 0, 1), // addi x1,x0,1
                EncodeB(0, 1, 1, 8),       // beq x1,x1,+8
                EncodeI(0x13, 5, 0, 0, 99),// addi x5,x0,99 (skip)
                EncodeI(0x13, 3, 0, 0, 7), // addi x3,x0,7
                Ebreak
            );

            Run(cpu);

            Assert.Equal(0u, regs.Read(5));
            Assert.Equal(7u, regs.Read(3));
        }

        // ---------------------------------------------------------
        // 5. NOT TAKEN BRANCH
        // ---------------------------------------------------------

        [Fact]
        public void NotTakenBranch_ShouldContinueSequentialExecution() {
            var (cpu, regs, _) = CreateCpu(
                EncodeI(0x13, 1, 0, 0, 1),  // addi x1,x0,1
                EncodeI(0x13, 2, 0, 0, 2),  // addi x2,x0,2
                EncodeB(0, 1, 2, 8),        // beq x1,x2,+8 (not taken)
                EncodeI(0x13, 3, 0, 0, 10), // addi x3,x0,10
                Ebreak
            );

            Run(cpu);

            Assert.Equal(10u, regs.Read(3));
        }
    }

}


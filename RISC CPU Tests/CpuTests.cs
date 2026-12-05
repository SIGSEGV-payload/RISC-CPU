using RISC_CPU.Simulator;
using RISC_CPU.Assembler;
using System;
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
        public void SimpleAddSub_ComputesInRegister()
        {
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
}

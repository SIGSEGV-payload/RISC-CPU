using RISC_CPU.Assembler;
using RISC_CPU.Isa;
using Xunit;

namespace RiscCpu.Tests
{
    // ============================================================
    //  End-to-end assembler tests.
    // ============================================================
    public class AssemblerTests
    {

        private static AssembledProgram Asm(string src) {
            return new Assembler().Assemble(src);
        }

        // ---------- basics ----------

        [Fact]
        public void SingleAddi_ProducesOneWord()
        {
            var p = Asm(@"
                .text
                _start:
                    addi a0, zero, 10
            ");
            Assert.Single(p.Code);
            Assert.Equal(0u, p.EntryPoint);
            Assert.Equal(0x00A00513u, p.Code[0]);
        }

        [Fact]
        public void EmptyData_IsEmptyArray()
        {
            var p = Asm(@"
                .text
                _start:
                    ecall
            ");
            Assert.Empty(p.Data);
        }

        [Fact]
        public void NoStartLabel_EntryPointIsZero()
        {
            var p = Asm(@"
                .text
                    addi a0, zero, 1
            ");
            Assert.Equal(0u, p.EntryPoint);
        }

        // ---------- labels + branches ----------

        [Fact]
        public void Loop_CollectsLabelAtCorrectOffset()
        {
            var p = Asm(@"
                .text
                _start:
                    addi a0, zero, 10
                    addi a1, zero, 0
                loop:
                    add  a1, a1, a0
                    addi a0, a0, -1
                    bne  a0, zero, loop
                    ecall
            ");

            Assert.Equal(6, p.Code.Length);
            Assert.True(p.Symbols.Contains("loop"));
            Assert.Equal(8u, p.Symbols.Get("loop", 0).Offset);
        }

        [Fact]
        public void BranchForward_ComputesPositiveOffset()
        {
            var p = Asm(@"
                .text
                _start:
                    beq zero, zero, skip
                    addi a0, zero, 1
                skip:
                    ecall
            ");

            // beq at pc=0, skip at pc=8 -> offset = +8
            // beq zero,zero,+8 -> 0x00000463
            Assert.Equal(0x00000463u, p.Code[0]);
        }

        // ---------- data ----------

        [Fact]
        public void DataWordMultipleValues_AllEmitted()
        {
            var p = Asm(@"
                .data
                nums: .word 1, 2, 3

                .text
                _start:
                    ecall
            ");

            Assert.Equal(12, p.Data.Length);
            Assert.Equal(1, BitConverter.ToInt32(p.Data, 0));
            Assert.Equal(2, BitConverter.ToInt32(p.Data, 4));
            Assert.Equal(3, BitConverter.ToInt32(p.Data, 8));
        }

        [Fact]
        public void DataString_EmitsBytesPlusNul()
        {
            var p = Asm(@"
                .data
                msg: .string ""Hi""

                .text
                _start:
                    ecall
            ");

            Assert.Equal(3, p.Data.Length);
            Assert.Equal((byte)'H', p.Data[0]);
            Assert.Equal((byte)'i', p.Data[1]);
            Assert.Equal(0, p.Data[2]);
        }

        [Fact]
        public void DataWordLabelInCode_ResolvesToTextOffset()
        {
            var p = Asm(@"
                .data
                ptr: .word target

                .text
                _start:
                    ecall
                target:
                    ecall
            ");

            // _start at pc=0, target at pc=4
            // .word target -> 4
            Assert.Equal(4, BitConverter.ToInt32(p.Data, 0));
        }

        [Fact]
        public void DataWordLabelInData_ResolvesToDataBasePlusOffset()
        {
            var p = Asm(@"
                .data
                first:  .word 0
                ptr:    .word first

                .text
                _start:
                    ecall
            ");

            // .text has 1 instruction -> DataBase = 4
            // first offset in .data = 0 -> absolute = 4 + 0 = 4
            Assert.Equal(4, BitConverter.ToInt32(p.Data, 4));
        }

        // ---------- pseudo ----------

        [Fact]
        public void Nop_ExpandsToAddiZero()
        {
            var p = Asm(@"
                .text
                _start:
                    nop
            ");
            Assert.Single(p.Code);
            Assert.Equal(0x00000013u, p.Code[0]); // addi zero, zero, 0
        }

        [Fact]
        public void LiSmall_ExpandsToSingleAddi()
        {
            var p = Asm(@"
                .text
                _start:
                    li a0, 42
            ");
            Assert.Single(p.Code);
        }

        [Fact]
        public void LiLarge_ExpandsToLuiAndAddi()
        {
            var p = Asm(@"
                .text
                _start:
                    li a0, 0x12345
            ");
            Assert.Equal(2, p.Code.Length);
        }

        // ---------- errors ----------

        [Fact]
        public void LabelOutsideSection_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                foo:
                    addi a0, zero, 1
            "));
        }

        [Fact]
        public void DuplicateLabel_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .text
                foo:
                    nop
                foo:
                    nop
            "));
        }

        [Fact]
        public void DuplicateTextSection_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .text
                .text
                _start:
                    ecall
            "));
        }

        [Fact]
        public void DataDirectiveInText_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .text
                _start:
                    .word 1
            "));
        }

        [Fact]
        public void InstructionInData_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .data
                foo: addi a0, zero, 1
            "));
        }

        [Fact]
        public void BranchIntoData_Throws()
        {
            var ex = Assert.Throws<AsmException>(() => Asm(@"
                .data
                target: .word 0

                .text
                _start:
                    beq zero, zero, target
            "));
            Assert.Contains(".data", ex.Message);
        }

        [Fact]
        public void SpaceNegative_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .data
                buf: .space -1

                .text
                _start: ecall
            "));
        }

        [Fact]
        public void StringInWord_Throws()
        {
            Assert.Throws<AsmException>(() => Asm(@"
                .data
                bad: .word ""hello""

                .text
                _start: ecall
            "));
        }
    }
}
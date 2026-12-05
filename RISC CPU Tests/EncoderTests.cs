using RISC_CPU.Isa;
using Xunit;

namespace RiscCpu.Tests {
    // ============================================================
    //  Encoder-level tests.
    //  Reference values come from the RV32I spec and from
    //  Patterson & Hennessy, so a failure here means our bit
    //  layout is wrong.
    // ============================================================
    public class EncoderTests {
        [Fact]
        public void Add_X1_X2_X3_EncodesTo_0x003100B3() {
            uint word = Encoder.Encode(COMMANDS.ADD,
                rd: 1, rs1: 2, rs2: 3, imm: 0);
            Assert.Equal(0x003100B3u, word);
        }

        [Fact]
        public void Sub_X1_X2_X3_EncodesWithFunct7_0x40000000() {
            uint word = Encoder.Encode(COMMANDS.SUB,
                rd: 1, rs1: 2, rs2: 3, imm: 0);
            // funct7 = 0100000 -> bit 30 set
            Assert.Equal(0x403100B3u, word);
        }

        [Fact]
        public void Lw_X1_0_X2_EncodesTo_0x00012083() {
            uint word = Encoder.Encode(COMMANDS.LW,
                rd: 1, rs1: 2, rs2: 0, imm: 0);
            Assert.Equal(0x00012083u, word);
        }

        [Fact]
        public void Sw_X1_0_X2_EncodesTo_0x00112023() {
            uint word = Encoder.Encode(COMMANDS.SW,
                rd: 0, rs1: 2, rs2: 1, imm: 0);
            Assert.Equal(0x00112023u, word);
        }

        [Fact]
        public void Addi_X1_X2_10_EncodesTo_0x00A10093() {
            uint word = Encoder.Encode(COMMANDS.ADDI,
                rd: 1, rs1: 2, rs2: 0, imm: 10);
            Assert.Equal(0x00A10093u, word);
        }

        [Fact]
        public void Beq_X1_X2_8_EncodesTo_0x00208463() {
            uint word = Encoder.Encode(COMMANDS.BEQ,
                rd: 0, rs1: 1, rs2: 2, imm: 8);
            Assert.Equal(0x00208463u, word);
        }

        [Fact]
        public void Lui_A0_0x12345_EncodesWithUpper20() {
            // lui a0, 0x12345 -> 0x12345537
            uint word = Encoder.Encode(COMMANDS.LUI,
                rd: 10, rs1: 0, rs2: 0, imm: 0x12345);
            Assert.Equal(0x12345537u, word);
        }

        [Fact]
        public void Srai_X1_X2_4_EncodesFunct7IntoImmField() {
            // srai x1, x2, 4 -> funct7 = 0b0100000, shamt = 4
            // imm field = (0b0100000 << 5) | 4 = 0x404
            // word = (0x404 << 20) | (2 << 15) | (0b101 << 12) | (1 << 7) | 0x13
            //      = 0x40412093
            uint word = Encoder.Encode(COMMANDS.SRAI,
                rd: 1, rs1: 2, rs2: 0, imm: 4);
            Assert.Equal(0b0100000_00100_00010_101_00001_0010011u, word);
        }

        // ---------- range / alignment checks ----------

        [Fact]
        public void Addi_OutOfRange_Throws() {
            Assert.Throws<EncodeException>(() =>
                Encoder.Encode(COMMANDS.ADDI,
                    rd: 1, rs1: 0, rs2: 0, imm: 5000));
        }

        [Fact]
        public void Addi_OutOfRangeNegative_Throws() {
            Assert.Throws<EncodeException>(() =>
                Encoder.Encode(COMMANDS.ADDI,
                    rd: 1, rs1: 0, rs2: 0, imm: -5000));
        }

        [Fact]
        public void Beq_OddOffset_Throws() {
            Assert.Throws<EncodeException>(() =>
                Encoder.Encode(COMMANDS.BEQ,
                    rd: 0, rs1: 1, rs2: 2, imm: 3));
        }

        [Fact]
        public void Jal_OddOffset_Throws() {
            Assert.Throws<EncodeException>(() =>
                Encoder.Encode(COMMANDS.JAL,
                    rd: 1, rs1: 0, rs2: 0, imm: 5));
        }
    }
}
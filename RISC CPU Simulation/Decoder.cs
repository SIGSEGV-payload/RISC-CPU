using System;
using RISC_CPU.Isa;

namespace RISC_CPU.Simulator {
    // ============================================================
    //  Raised when a 32-bit word cannot be decoded.
    // ============================================================
    public sealed class DecodeException : Exception {
        public DecodeException(string message) : base(message) { }
    }

    // ============================================================
    //  Decodes a 32-bit RISC-V word back into a semantic
    //  Instruction. Mirrors Encoder; together they form a
    //  round-trip.
    // ============================================================
    public static class Decoder {
        public static Instruction Decode(uint raw, uint pc) {
            byte opcode = (byte)(raw & 0x7F);
            byte rdRaw  = (byte)((raw >> 7) & 0x1F);
            byte funct3 = (byte)((raw >> 12) & 0x07);
            byte rs1Raw = (byte)((raw >> 15) & 0x1F);
            byte rs2Raw = (byte)((raw >> 20) & 0x1F);
            byte funct7 = (byte)((raw >> 25) & 0x7F);

            if (!TryLookup((OPCODES)opcode, funct3, funct7, out var cmd, out var desc))
                throw new DecodeException(
                    $"unknown instruction 0x{raw:X8} " +
                    $"(opcode=0b{opcode:b7}, funct3=0b{funct3:b3}, funct7=0b{funct7:b7})");

            int imm = ExtractImmediate(desc, raw);

            // ecall and ebreak share their encoding key; only the
            // imm field (funct12) tells them apart.
            if (cmd == COMMANDS.ECALL && imm == 1) {
                cmd = COMMANDS.EBREAK;
                desc = InstructionSet.GetDescriptor(cmd);
            }

            // Register presence follows from the format, with a
            // special case for system commands that use none.
            byte? rd, rs1, rs2;
            if (desc.Format == FORMATS.R) {
                rd = rdRaw; rs1 = rs1Raw; rs2 = rs2Raw;
            }
            else if (desc.Format == FORMATS.I) {
                if (cmd is COMMANDS.ECALL or COMMANDS.EBREAK) {
                    rd = rs1 = rs2 = null;
                }
                else {
                    rd = rdRaw; rs1 = rs1Raw; rs2 = null;
                }
            }
            else if (desc.Format == FORMATS.S) {
                rd = null; rs1 = rs1Raw; rs2 = rs2Raw;
            }
            else if (desc.Format == FORMATS.B) {
                rd = null; rs1 = rs1Raw; rs2 = rs2Raw;
            }
            else if (desc.Format == FORMATS.U) {
                rd = rdRaw; rs1 = null; rs2 = null;
            }
            else if (desc.Format == FORMATS.J) {
                rd = rdRaw; rs1 = null; rs2 = null;
            }
            else {
                rd = rs1 = rs2 = null;
            }

            return new Instruction(
                Command: cmd,
                Format: desc.Format,
                Raw: raw,
                Pc: pc,
                Rd: rd,
                Rs1: rs1,
                Rs2: rs2,
                Imm: imm);
        }

        private static bool TryLookup(
            OPCODES opcode, byte funct3, byte funct7,
            out COMMANDS cmd, out InstructionDescriptor desc
        ) {

            if (InstructionSet.TryGetCommand(opcode, funct3, funct7, out cmd)) {
                desc = InstructionSet.GetDescriptor(cmd);
                return true;
            }

            if (InstructionSet.TryGetCommand(opcode, funct3, null, out cmd)) {
                desc = InstructionSet.GetDescriptor(cmd);
                return true;
            }

            if (InstructionSet.TryGetCommand(opcode, null, null, out cmd)) {
                desc = InstructionSet.GetDescriptor(cmd);
                return true;
            }

            cmd = default;
            desc = null!;
            return false;
        }

        private static int ExtractImmediate(InstructionDescriptor desc, uint raw) {
            switch (desc.Format) {
                case FORMATS.R:
                    return 0;

                case FORMATS.I: {
                    int imm12 = SignExtend((raw >> 20) & 0xFFF, 12);

                    if (desc.Command is COMMANDS.SLLI or COMMANDS.SRLI or COMMANDS.SRAI)
                        return imm12 & 0x1F;

                    return imm12;
                }

                case FORMATS.S: {
                    uint hi = (raw >> 25) & 0x7F;
                    uint lo = (raw >> 7) & 0x1F;
                    return SignExtend((hi << 5) | lo, 12);
                }

                case FORMATS.B: {
                    uint b12   = (raw >> 31) & 1;
                    uint b11   = (raw >> 7)  & 1;
                    uint b10_5 = (raw >> 25) & 0x3F;
                    uint b4_1  = (raw >> 8)  & 0xF;
                    uint u = (b12 << 12) | (b11 << 11) | (b10_5 << 5) | (b4_1 << 1);
                    return SignExtend(u, 13);
                }

                case FORMATS.U:
                    return (int)(raw & 0xFFFFF000);

                case FORMATS.J: {
                    uint j20    = (raw >> 31) & 1;
                    uint j10_1  = (raw >> 21) & 0x3FF;
                    uint j11    = (raw >> 20) & 1;
                    uint j19_12 = (raw >> 12) & 0xFF;
                    uint u = (j20 << 20) | (j19_12 << 12) | (j11 << 11) | (j10_1 << 1);
                    return SignExtend(u, 21);
                }

                default:
                    throw new DecodeException($"unsupported format {desc.Format}");
            }
        }

        private static int SignExtend(uint value, int bits) {
            int shift = 32 - bits;
            return (int)(value << shift) >> shift;
        }
    }
}
using System;
using System.Globalization;
using System.IO;
using System.Text;
using RISC_CPU.Assembler;

namespace RISC_CPU.Cli {
    // ============================================================
    //  Writes a human-readable listing:
    //
    //    0000: 00A00513    addi a0, zero, 10
    //    0004: 00000593    addi a1, zero, 0
    //
    //  Columns: byte offset, encoded word, decoded mnemonic.
    //  The mnemonic comes from the instruction descriptor, which
    //  is why the ListingWriter links against the ISA registry.
    // ============================================================
    internal static class ListingWriter {
        public static void Write(string path, AssembledProgram program) {
            using var w = new StreamWriter(path, false, Encoding.UTF8);

            w.WriteLine($"; entry point: 0x{program.EntryPoint:X8}");
            w.WriteLine($"; code size:   {program.Code.Length * 4} bytes");
            w.WriteLine($"; data size:   {program.Data.Length} bytes");
            w.WriteLine();

            for (int i = 0; i < program.Code.Length; i++) {
                uint word = program.Code[i];
                int offset = i * 4;

                // We do not have a decoder yet; print the raw word plus
                // an opcode hint taken from the top 7 bits.
                uint opcode = word & 0x7F;
                string op = DescribeOpcode(opcode);

                w.WriteLine($"{offset:X4}: {word:X8}    {op}");
            }

            if (program.Data.Length > 0) {
                w.WriteLine();
                w.WriteLine("; data section:");

                for (int i = 0; i < program.Data.Length; i++) {
                    w.WriteLine($"{i:X4}: {program.Data[i]:X2}");
                }
            }
        }

        private static string DescribeOpcode(uint opcode) => opcode switch {
            0b0110011 => "R-type",
            0b0010011 => "I-type",
            0b0000011 => "LOAD",
            0b0100011 => "STORE",
            0b1100011 => "BRANCH",
            0b1101111 => "JAL",
            0b1100111 => "JALR",
            0b0110111 => "LUI",
            0b0010111 => "AUIPC",
            0b1110011 => "SYSTEM",
            _         => $"opcode {opcode:B7}",
        };
    }
}
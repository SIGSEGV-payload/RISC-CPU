using System;
using System.IO;
using System.Text;
using RISC_CPU.Assembler;

namespace RISC_CPU.Cli {
    // ============================================================
    //  Writes the assembled program to a self-contained binary
    //  file with a fixed header.
    //
    //  Layout (little-endian):
    //    offset  size  field
    //    0       4     magic 'R','C','P','U'
    //    4       4     version (currently 1)
    //    8       4     entry point offset in bytes (from start of code)
    //    12      4     code size in bytes
    //    16      4     data size in bytes
    //    20      ...   code bytes
    //    20+code ...   data bytes
    // ============================================================
    internal static class ProgramBinaryWriter {
        public const uint Magic = 0x55504352;   // 'R','C','P','U' little-endian
        public const uint Version = 1;

        public static void Write(string path, AssembledProgram program) {
            using var fs = File.Create(path);
            using var bw = new BinaryWriter(fs);

            bw.Write(Magic);
            bw.Write(Version);
            bw.Write((uint)program.EntryPoint);
            bw.Write((uint)(program.Code.Length * 4));
            bw.Write((uint)program.Data.Length);

            // code: uint[] -> little-endian bytes
            foreach (uint w in program.Code) {
                bw.Write(w);  // BinaryWriter uses little-endian by default
            }

            bw.Write(program.Data);
        }
    }
}
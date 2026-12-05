using RISC_CPU.Assembler;
using System;
using System.Collections.Generic;
using System.Text;

namespace RISC_CPU_Simulation.Cli {
    internal class ProgramBinaryReader {
        public const uint Magic = 0x55504352;   // 'R','C','P','U' little-endian

        public static void Read(string path, out AssembledProgram program) {
            using var fs = File.OpenRead(path);
            using var reader = new BinaryReader(fs);

            if (reader.ReadUInt32() != Magic)
                throw new Exception("File is not executable");

            reader.ReadUInt32(); // Version
            uint EntryPoint = reader.ReadUInt32();
            uint CodeLength = reader.ReadUInt32() / 4;
            uint DataLength = reader.ReadUInt32();

            uint[] Code = new uint[CodeLength];
            byte[] Data = new byte[DataLength];

            // code: uint[] -> little-endian bytes
            for (uint command = 0; command < CodeLength; command += 1) {
                Code[command] = reader.ReadUInt32();
            }

            program = new AssembledProgram() {
                Code = Code, Data = Data,
                TextBase = 0, DataBase = CodeLength * 4,
                EntryPoint = EntryPoint,
                Symbols = new SymbolTable()
            };
        }
    }
}

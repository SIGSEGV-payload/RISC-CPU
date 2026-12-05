using RISC_CPU.Isa;
using RISC_CPU.Simulator.Core;

namespace RISC_CPU.Simulator.Pipeline {
    public struct IfIdRegister {
        public bool Valid;
        public uint Pc;
        public uint InstructionWord;
    }

    public struct IdExRegister {
        public bool Valid;

        public COMMANDS Command;
        public FORMATS Format;
        public uint Pc;
        public uint InstructionWord;

        public uint Rs1Value;
        public uint Rs2Value;
        public int Imm;

        public byte Rd;
        public byte Rs1;
        public byte Rs2;

        public Control Control;
    }

    public struct ExMemRegister {
        public bool Valid;

        public COMMANDS Command;
        public uint Pc;
        public uint InstructionWord;

        public uint AluResult;
        public uint StoreValue;
        public byte Rd;
        public Control Control;
    }

    public struct MemWbRegister {
        public bool Valid;

        public COMMANDS Command;
        public uint Pc;
        public uint InstructionWord;

        public uint Result;
        public byte Rd;
        public Control Control;
    }
}
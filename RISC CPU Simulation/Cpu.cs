using RISC_CPU.Assembler;
using RISC_CPU.Simulator.Core;
using RISC_CPU.Simulator.Pipeline;

namespace RISC_CPU.Simulator {
    // ============================================================
    //  High-level facade around the register file, memory and
    //  pipeline. This is what tests and the CLI should use.
    // ============================================================
    public sealed class Cpu {
        public RegisterFile Registers { get; }
        public Memory Memory { get; }
        public Pipeline.Pipeline Pipeline { get; }

        public bool Halted => Pipeline.Halted;
        public string? HaltReason => Pipeline.HaltReason;
        public ulong Cycles => Pipeline.Cycles;
        public ulong InstructionsRetired => Pipeline.InstructionsRetired;

        private Cpu(RegisterFile regs, Memory mem, Pipeline.Pipeline pipeline) {
            Registers = regs;
            Memory = mem;
            Pipeline = pipeline;
        }

        public static Cpu FromProgram(AssembledProgram program, int memorySize = 64 * 1024) {
            var mem = new Memory(memorySize);
            mem.Load(0, program.ToMemoryImage());

            var regs = new RegisterFile();
            var pipeline = new Pipeline.Pipeline(regs, mem, (uint)program.EntryPoint);

            return new Cpu(regs, mem, pipeline);
        }

        public ulong Run(ulong maxCycles = 1_000_000) {
            ulong start = Pipeline.Cycles;

            while (!Pipeline.Halted && Pipeline.Cycles - start < maxCycles)
                Pipeline.Tick();

            return Pipeline.Cycles - start;
        }

        public void Step() => Pipeline.Tick();
    }
}
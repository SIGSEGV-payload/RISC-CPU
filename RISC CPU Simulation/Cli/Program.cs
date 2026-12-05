using RISC_CPU.Simulator;
using RISC_CPU.Simulator.Pipeline;

namespace RISC_CPU_Simulation.Cli {

    internal class Program {
        private const string ToolName = "RiscCpu.Simulation";
        private const string version = "0.1.0";

        static void Main(string[] args) {
            CommandLineOptions opts = CommandLine.Parse(args);

            if (opts.Error != null) throw new Exception(opts.Error);
            if (opts.ShowVersion) {
                Console.WriteLine(version);
                return;
            }
            if (opts.ShowHelp) {
                PrintHelp();
                return;
            }

            if (!File.Exists(opts.InputPath))
                throw new Exception($"File '{opts.InputPath}' does not exists");

            // May throw exception
            ProgramBinaryReader.Read(opts.InputPath, out var program);

            var simulation = Cpu.FromProgram(program);

            simulation.Pipeline.OnTrace += (trace) => {
                if (!opts.Trace) return;

                Console.WriteLine($"IF {trace.IfText,20:s}|ID {trace.IdText,-16:s}|EX {trace.ExText,-16:s}|ME {trace.MemText,-16:s}|WB {trace.WbText,-17:s}|");
                Console.WriteLine($"{trace.IfPc,8:x8}{"",15:s}|{trace.IdPc,8:x8}{"",11:s}|{trace.ExPc,8:x8}{"",11:s}|{trace.MemPc,8:x8}{"",11:s}|{trace.WbPc,8:x8}{"",12}|");
                Console.WriteLine(new String('-', 24 + 20 * 4 + 1));

                for (int row = 0; row < 4; row += 1) {
                    for (int reg = 0; reg < 8; reg += 1) {
                        int index = row * 8 + reg;
                        Console.Write($"r{index.ToString().PadLeft(2, '0')} {trace.regs.Span[index].ToString("X").PadLeft(8, '0')} ");
                    }
                    Console.Write("|\n");
                }

                Console.WriteLine(new String('-', 24 + 20 * 4 + 1));
            };

            if (opts.Stepping) {
                while (!simulation.Halted && simulation.Cycles < 10_000) {
                    simulation.Step();
                    while (Console.ReadKey(false).Key != ConsoleKey.Enter);
                }
            } else simulation.Run();
        }

        private static void PrintHelp() {
            Console.WriteLine($"""
                {ToolName} — assembler for the RISC CPU course project

                Usage:
                  {ToolName} <input.asm> [options]

                Options:
                  -t, --trace            shows states of processor, including
                                         conveyor and registers
                  --steps                inserts pause between ticks of processor
                                         Enter to continuing

                  -h, --help             show this help and exit
                  -v, --version          show version and exit

                Examples:
                  {ToolName} program.bin
                  {ToolName} program.bin --steps -t
                  {ToolName} program.bin --trace
                """);
        }
    }
}

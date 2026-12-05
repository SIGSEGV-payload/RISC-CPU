using System;
using System.IO;
using RISC_CPU.Assembler;

namespace RISC_CPU.Cli {
    // ============================================================
    //  Command-line front end for the assembler.
    //
    //  Usage:
    //    RiscCpu.Cli <input.asm> [options]
    //
    //  Exit codes:
    //    0  success
    //    1  assembler error
    //    2  command-line error
    //    3  I/O error
    // ============================================================
    internal static class Program {
        private const string ToolName = "RiscCpu.Cli";

        private static int Main(string[] args) {
            var opts = CommandLine.Parse(args);

            if (opts.ShowHelp) {
                PrintHelp();
                return 0;
            }
            if (opts.ShowVersion) {
                Console.WriteLine($"{ToolName} {typeof(Program).Assembly.GetName().Version}");
                return 0;
            }
            if (opts.Error != null) {
                Console.Error.WriteLine($"error: {opts.Error}");
                Console.Error.WriteLine($"try '{ToolName} --help'");
                return 2;
            }

            string input = opts.InputPath!;
            if (!File.Exists(input)) {
                Console.Error.WriteLine($"error: input file '{input}' does not exist");
                return 2;
            }

            string source;
            try {
                source = File.ReadAllText(input);
            }
            catch (IOException ex) {
                Console.Error.WriteLine($"error: cannot read '{input}': {ex.Message}");
                return 3;
            }

            AssembledProgram program;
            try {
                program = new Assembler.Assembler().Assemble(source);
            }
            catch (AsmException ex) {
                Console.Error.WriteLine($"{input}({ex.LineNumber}): {ex.Message}");
                return 1;
            }

            // resolve the output path
            string outputRaw = opts.OutputPath ?? CommandLine.DefaultOutputPath(input);
            string output = CommandLine.ResolveOutputPath(outputRaw, input, ".bin");

            // ensure the target directory exists
            try {
                string? outDir = Path.GetDirectoryName(output);
                if (!string.IsNullOrEmpty(outDir))
                    Directory.CreateDirectory(outDir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                Console.Error.WriteLine($"error: cannot create output directory: {ex.Message}");
                return 3;
            }

            try {
                ProgramBinaryWriter.Write(output, program);
            }
            catch (IOException ex) {
                Console.Error.WriteLine($"error: cannot write '{output}': {ex.Message}");
                return 3;
            }

            // listing, if requested
            if (opts.ListingPath != null) {
                string listing = CommandLine.ResolveOutputPath(opts.ListingPath, input, ".lst");

                try {
                    string? lstDir = Path.GetDirectoryName(listing);
                    if (!string.IsNullOrEmpty(lstDir))
                        Directory.CreateDirectory(lstDir);

                    ListingWriter.Write(listing, program);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                    Console.Error.WriteLine($"error: cannot write '{listing}': {ex.Message}");
                    return 3;
                }

                Console.WriteLine($"listing:   {listing}");
            }

            Console.WriteLine($"assembled: {input} -> {output} " +
                              $"({program.Code.Length} instructions, " +
                              $"{program.Data.Length} data bytes)");
            return 0;
        }

        private static void PrintHelp() {
            Console.WriteLine($"""
                {ToolName} — assembler for the RISC CPU course project

                Usage:
                  {ToolName} <input.asm> [options]

                Options:
                  -o, --output <path>    write binary output to <path>
                                         (default: input name with .bin)
                  -l, --listing <path>   also write a text listing
                  -h, --help             show this help and exit
                  -v, --version          show version and exit

                Examples:
                  {ToolName} program.asm
                  {ToolName} program.asm -o build/out.bin
                  {ToolName} program.asm -o out.bin -l out.lst
                """);
        }
    }
}
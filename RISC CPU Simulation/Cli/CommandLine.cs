using Microsoft.VisualBasic.FileIO;
using System;
using System.Collections.Generic;
using System.Text;

namespace RISC_CPU_Simulation.Cli {
    // ============================================================
    //  Parsed command-line options.
    // ============================================================
    internal sealed class CommandLineOptions {
        public string? InputPath;
        public bool Trace;
        public bool Stepping;
        public bool ShowHelp;
        public bool ShowVersion;
        public string? Error;
    }

    // ============================================================
    //  A tiny hand-written parser: no external packages, no
    //  surprises. Supports "-x value", "--long value" and
    //  "--long=value" forms.
    // ============================================================
    internal static class CommandLine {
        public static CommandLineOptions Parse(string[] args) {
            var opts = new CommandLineOptions();

            for (int index = 0; index < args.Length; index += 1) {
                string arg = args[index];

                switch (arg) {
                    case "-h":
                    case "--help":
                        opts.ShowHelp = true;
                        return opts;
                    case "-v":
                    case "--version":
                        opts.ShowVersion = true;
                        return opts;

                    case "-t":
                    case "--trace":
                        opts.Trace = true;
                        break;
                    case "--steps":
                        opts.Stepping = true;
                        break;

                    case "--input":
                        if (!TryTakeValue(args, index, out string path)) {
                            opts.Error = $"option '--input' requires a value";
                            return opts; // Return Error
                        }
                        opts.InputPath = path;
                        break;

                    default:
                        if (arg.StartsWith("--input=")) {
                            int is_quoted = arg.Contains("\"") ? 1 : 0;

                            opts.InputPath = arg.Substring("--input=".Length + is_quoted, arg.Length - is_quoted);
                        } else if (arg.StartsWith("-")) {
                            opts.Error = $"unknown option '{arg}'";
                            return opts;
                        }
                        if (opts.InputPath != null) {
                            opts.Error = $"unexpected extra argument '{arg}'";
                            return opts;
                        }

                        opts.InputPath = arg;
                        break;
                }
            }

            if (opts.InputPath == null)
                opts.Error = "no input file specified";

            return opts;
        }

        private static bool TryTakeValue(
            string[] args, int i, out string value
        ) {

            if (i + 1 >= args.Length) {
                value = "";
                return false;
            }
            value = args[i + 1];
            return true;
        }
    }
}
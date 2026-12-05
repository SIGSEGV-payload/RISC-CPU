using System;
using System.Collections.Generic;
using System.IO;

namespace RISC_CPU.Cli {
    // ============================================================
    //  Parsed command-line options.
    // ============================================================
    internal sealed class CommandLineOptions {
        public string? InputPath;
        public string? OutputPath;
        public string? ListingPath;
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

            for (int i = 0; i < args.Length; i++) {
                string a = args[i];

                switch (a) {
                    case "-h":
                    case "--help":
                        opts.ShowHelp = true;
                        return opts;

                    case "-v":
                    case "--version":
                        opts.ShowVersion = true;
                        return opts;

                    case "-o":
                    case "--output":
                        if (!TryTakeValue(args, ref i, a, out var outVal, opts)) return opts;
                        opts.OutputPath = outVal;
                        break;

                    case "-l":
                    case "--listing":
                        if (!TryTakeValue(args, ref i, a, out var lstVal, opts)) return opts;
                        opts.ListingPath = lstVal;
                        break;

                    default:
                        if (a.StartsWith("--output=")) {
                            opts.OutputPath = a["--output=".Length..];
                        }
                        else if (a.StartsWith("--listing=")) {
                            opts.ListingPath = a["--listing=".Length..];
                        }
                        else if (a.StartsWith("-")) {
                            opts.Error = $"unknown option '{a}'";
                            return opts;
                        }
                        else {
                            if (opts.InputPath != null) {
                                opts.Error = $"unexpected extra argument '{a}'";
                                return opts;
                            }
                            opts.InputPath = a;
                        }
                        break;
                }
            }

            if (opts.InputPath == null)
                opts.Error = "no input file specified";

            return opts;
        }

        private static bool TryTakeValue(
            string[] args, ref int i, string option,
            out string value, CommandLineOptions opts
        ) {

            if (i + 1 >= args.Length) {
                opts.Error = $"option '{option}' requires a value";
                value = "";
                return false;
            }
            value = args[++i];
            return true;
        }

        // ============================================================
        //  Derive the output path from the input path if the user
        //  did not provide one: replace .asm with .bin.
        // ============================================================
        public static string DefaultOutputPath(string inputPath) {
            string dir = Path.GetDirectoryName(inputPath) ?? ".";
            string name = Path.GetFileNameWithoutExtension(inputPath);
            return Path.Combine(dir, name + ".bin");
        }

        // ============================================================
        //  Resolve a user-provided path.
        //
        //  If the path looks like a directory (exists as a directory,
        //  or ends with a path separator), the file is placed inside
        //  it using the input file's base name plus the given
        //  extension. Otherwise the path is treated as a file path.
        //
        //  Examples (input = "src/prog.asm"):
        //    "-o out"        and out/ exists    -> "out/prog.bin"
        //    "-o out/"                          -> "out/prog.bin"
        //    "-o out.bin"                       -> "out.bin"
        // ============================================================
        public static string ResolveOutputPath(
            string rawPath, string inputPath, string extension
        ) {

            if (LooksLikeDirectory(rawPath)) {
                string dir = rawPath.TrimEnd('/', '\\');
                if (dir.Length == 0) dir = ".";
                string name = Path.GetFileNameWithoutExtension(inputPath);
                return Path.Combine(dir, name + extension);
            }

            return rawPath;
        }

        // ============================================================
        //  A path is treated as a directory if:
        //    - it already exists on disk as a directory, or
        //    - it ends with '/' or '\'
        // ============================================================
        private static bool LooksLikeDirectory(string path) {
            if (path.Length == 0) return false;
            if (path[^1] == '/' || path[^1] == '\\') return true;

            try {
                return Directory.Exists(path);
            }
            catch {
                // Invalid characters etc. — treat as a file path; the
                // later write will surface the real I/O error.
                return false;
            }
        }
    }
}
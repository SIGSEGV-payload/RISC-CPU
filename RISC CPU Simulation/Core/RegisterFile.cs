using System;

namespace RISC_CPU.Simulator.Core {
    // ============================================================
    //  32 general-purpose registers. x0 is hard-wired to zero:
    //  reads always return 0, writes to it are ignored.
    // ============================================================
    public sealed class RegisterFile {
        private readonly uint[] _regs = new uint[32];

        public uint Read(byte index) {
            return _regs[index];
        }

        public void Write(byte index, uint value) {
            if (index == 0) return;
            _regs[index] = value;
        }

        public ReadOnlyMemory<uint> Snapshot() => _regs;

        public void Reset() => Array.Clear(_regs);
    }
}
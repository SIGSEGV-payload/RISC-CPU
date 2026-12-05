using System;

namespace RISC_CPU.Simulator.Core {
    // ============================================================
    //  Raised on out-of-range memory access. The pipeline catches
    //  it and halts with a diagnostic message.
    // ============================================================
    public sealed class MemoryAccessException : Exception {
        public uint Address { get; }
        public int Width { get; }

        public MemoryAccessException(uint address, int width)
            : base($"out-of-range memory access at 0x{address:X8} ({width} byte(s))") {
            Address = address;
            Width = width;
        }
    }

    // ============================================================
    //  A flat little-endian memory. The simulation uses a single
    //  address space for both instructions and data (von Neumann).
    // ============================================================
    public sealed class Memory {
        private readonly byte[] _bytes;

        public int Size => _bytes.Length;

        public Memory(int sizeBytes = 64 * 1024) {
            if (sizeBytes <= 0 || (sizeBytes % 4) != 0)
                throw new ArgumentException("memory size must be a positive multiple of 4");
            _bytes = new byte[sizeBytes];
        }

        public void Load(int baseAddress, byte[] image) {
            if (baseAddress < 0 || baseAddress + image.Length > _bytes.Length)
                throw new ArgumentException("image does not fit in memory");
            Buffer.BlockCopy(image, 0, _bytes, baseAddress, image.Length);
        }

        // ---------- instruction fetch ----------

        public uint FetchWord(uint address) {
            Check(address, 4);
            return (uint)(_bytes[address]
                        | (_bytes[address + 1] << 8)
                        | (_bytes[address + 2] << 16)
                        | (_bytes[address + 3] << 24));
        }

        // ---------- loads ----------

        public uint LoadWord(uint address) => FetchWord(address);

        public uint LoadHalfUnsigned(uint address) {
            Check(address, 2);
            return (uint)(_bytes[address] | (_bytes[address + 1] << 8));
        }

        public int LoadHalfSigned(uint address) => (short)LoadHalfUnsigned(address);

        public uint LoadByteUnsigned(uint address) {
            Check(address, 1);
            return _bytes[address];
        }

        public int LoadByteSigned(uint address) => (sbyte)LoadByteUnsigned(address);

        // ---------- stores ----------

        public void StoreWord(uint address, uint value) {
            Check(address, 4);
            _bytes[address]     = (byte)(value & 0xFF);
            _bytes[address + 1] = (byte)((value >> 8) & 0xFF);
            _bytes[address + 2] = (byte)((value >> 16) & 0xFF);
            _bytes[address + 3] = (byte)((value >> 24) & 0xFF);
        }

        public void StoreHalf(uint address, uint value) {
            Check(address, 2);
            _bytes[address]     = (byte)(value & 0xFF);
            _bytes[address + 1] = (byte)((value >> 8) & 0xFF);
        }

        public void StoreByte(uint address, uint value) {
            Check(address, 1);
            _bytes[address] = (byte)(value & 0xFF);
        }

        private int Check(uint address, int width) {
            if (address + (uint)width > (uint)_bytes.Length)
                throw new MemoryAccessException(address, width);
            return (int)address;
        }
    }
}
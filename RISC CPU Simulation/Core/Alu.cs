namespace RISC_CPU.Simulator.Core {
    // ============================================================
    //  Pure arithmetic and logic. No side effects, no state.
    // ============================================================
    public static class Alu {
        public static uint Add(uint a, uint b) => a + b;
        public static uint Sub(uint a, uint b) => a - b;
        public static uint And(uint a, uint b) => a & b;
        public static uint Or(uint a, uint b)  => a | b;
        public static uint Xor(uint a, uint b) => a ^ b;
        public static uint Sll(uint a, uint b) => a << (int)(b & 0x1F);
        public static uint Srl(uint a, uint b) => a >> (int)(b & 0x1F);
        public static uint Sra(uint a, uint b) => (uint)((int)a >> (int)(b & 0x1F));

        public static uint Slt(uint a, uint b)  => (int)a < (int)b ? 1u : 0u;
        public static uint Sltu(uint a, uint b) => a < b           ? 1u : 0u;
    }
}
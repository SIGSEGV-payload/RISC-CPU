namespace RISC_CPU.Simulator.Pipeline {
    public enum ForwardSource {
        Register,
        ExMem,
        MemWb,
    }

    public readonly record struct ForwardingDecision(
        ForwardSource Rs1Source,
        ForwardSource Rs2Source
    );

    // ============================================================
    //  Decides where each ALU operand comes from.
    //
    //  Priority:
    //    1. EX/MEM if it writes the same register and is not a load
    //       (a load's value is not ready until MEM/WB).
    //    2. MEM/WB if it writes the same register.
    //    3. Otherwise the value read in ID.
    // ============================================================
    public static class ForwardingUnit {
        public static ForwardingDecision Decide(
            in IdExRegister idEx,
            in ExMemRegister exMem,
            in MemWbRegister memWb
        ) {
            return new ForwardingDecision(
                Pick(idEx.Rs1, exMem, memWb),
                Pick(idEx.Rs2, exMem, memWb)
            );
        }

        private static ForwardSource Pick(
            byte reg, in ExMemRegister exMem, in MemWbRegister memWb
        ) {

            if (reg == 0) return ForwardSource.Register;

            if (exMem.Control.RegWrite
                && !exMem.Control.MemToReg
                && exMem.Rd == reg)
                return ForwardSource.ExMem;

            if (memWb.Control.RegWrite
                && memWb.Rd == reg)
                return ForwardSource.MemWb;

            return ForwardSource.Register;
        }
    }
}
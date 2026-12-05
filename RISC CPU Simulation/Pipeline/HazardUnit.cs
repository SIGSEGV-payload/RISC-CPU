namespace RISC_CPU.Simulator.Pipeline {
    public readonly record struct HazardSignals(
        bool StallIfId,
        bool FlushIfId,
        bool FlushIdEx
    );

    public class HazardException : Exception {
        public HazardException(string message) : base(message) { }
    }

    // ============================================================
    //  Stall / flush decisions.
    //
    //  - Load-use hazard: instruction in ID reads a register that
    //    the load currently in EX will write. We cannot forward a
    //    load's result from EX/MEM, so one stall cycle is needed.
    //  - Branch taken in EX: flush the two instructions in IF and ID.
    // ============================================================
    public static class HazardUnit {
        public static bool LoadUseHazard(
            byte idRs1, byte idRs2, in IdExRegister idEx
        ) {

            if (!idEx.Valid) return false;
            if (!idEx.Control.MemRead) return false;

            byte rd = idEx.Rd;
            if (rd == 0) return false;

            return idRs1 == rd || idRs2 == rd;
        }

        public static HazardSignals Decide(
            bool branchTaken, bool loaduseHazard
        ) {
            if (branchTaken)
                return BranchTaken();
            if (loaduseHazard)
                return LoadUseStall();

            return None();
        }

        public static bool IsNone(HazardSignals hazard) =>
            !(hazard.StallIfId || hazard.FlushIfId || hazard.FlushIdEx);

        public static HazardSignals BranchTaken() =>
            new(StallIfId: false, FlushIfId: true, FlushIdEx: true);

        public static HazardSignals LoadUseStall() =>
            new(StallIfId: true, FlushIfId: false, FlushIdEx: true);

        public static HazardSignals None() =>
            new(StallIfId: false, FlushIfId: false, FlushIdEx: false);
    }
}
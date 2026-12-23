namespace Perfume
{
    /// <summary>What made a bottle spray.</summary>
    public enum SprayMethod
    {
        /// <summary>A fingertip of the hand that does not hold the bottle, or of any hand while it rests.</summary>
        OtherHand,
        /// <summary>The index finger of the hand that holds the bottle (<see cref="OneHandPress"/>).</summary>
        OneHand,
        /// <summary>The thumb of the holding hand (<see cref="ThumbPress"/>, switched off).</summary>
        Thumb,
        /// <summary>A controller's trigger (development).</summary>
        Controller,
    }

    /// <summary>The names of the spray methods in the session file (Docs/DataDictionary.md).</summary>
    public static class SprayMethods
    {
        public static string Code(this SprayMethod method) => method switch
        {
            SprayMethod.OtherHand => "other_hand",
            SprayMethod.OneHand => "one_hand",
            SprayMethod.Thumb => "thumb",
            SprayMethod.Controller => "controller",
            _ => string.Empty,
        };
    }

    /// <summary>Why a press did not spray.</summary>
    public enum SprayRefusal { None, NotShown, CapOn, HoldingHand, JustHandled, Cooldown }
}

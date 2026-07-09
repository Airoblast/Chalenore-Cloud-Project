namespace SharedModels.DTO.Dealers
{
    /// <summary>
    /// Summary of a Dealers -> PWords banking detail sync run.
    /// </summary>
    public class dto_DealerBankSyncResult
    {
        /// <summary>PWords rows that were updated with dealer banking details.</summary>
        public int UpdatedUsers { get; set; }

        /// <summary>
        /// PWords rows linked to a dealer (via vw_DealerCodes.ActiveRepresentative)
        /// that were skipped because the dealer has no banking details captured.
        /// </summary>
        public int SkippedNoBankingDetails { get; set; }
    }
}

namespace Domain.Enums
{
    /// <summary>
    /// Admin handling state of a donor report. OPEN is the initial state (set on filing); an admin
    /// moves it through REVIEWING to a terminal RESOLVED or REJECTED. Each transition fires an
    /// automatic templated notification to the reporter.
    /// </summary>
    public enum ReportStatus
    {
        OPEN = 0,       // pending — just filed, not yet looked at
        REVIEWING = 1,  // an admin is investigating
        RESOLVED = 2,   // action taken / complaint upheld
        REJECTED = 3    // dismissed / no action warranted
    }
}

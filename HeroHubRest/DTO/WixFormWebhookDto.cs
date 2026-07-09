using System;
using System.Collections.Generic;

namespace HeroHubRest.DTO
{
    /// <summary>
    /// Represents the core submission details of a Wix Form.
    /// </summary>
    public class WixFormWebhookDto
    {
        public string? SubmissionId { get; set; }
        public string? FormId { get; set; }
        public string? FormName { get; set; }
        public DateTime? SubmissionDate { get; set; }
        public List<WixFormFieldDto>? Fields { get; set; }
        public string? ContactId { get; set; }
    }

    /// <summary>
    /// Represents an individual field in a Wix Form submission.
    /// </summary>
    public class WixFormFieldDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Label { get; set; }
        public string? Value { get; set; }
        public string? Type { get; set; }
    }

    /// <summary>
    /// Nested event details wrapper for Wix Automations.
    /// </summary>
    public class WixEventDto
    {
        public WixFormWebhookDto? Submission { get; set; }
    }

    /// <summary>
    /// Top-level wrapper for Wix Automations Webhooks.
    /// Wix often sends payloads wrapped under 'event' or 'submission'.
    /// </summary>
    public class WixAutomationWebhookWrapper
    {
        public WixFormWebhookDto? Submission { get; set; }
        public WixEventDto? Event { get; set; }
    }
}

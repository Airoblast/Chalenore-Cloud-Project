namespace SMSWizard_Cloud.Components.Dto
{
    public class GeminiPrompt
    {
        public string PromptKey { get; set; }
        public string PromptInstruction { get; set; }
        public string JsonSchemaDefinition { get; set; }
        public string Description { get; set; }
    }

    public class UpdatePromptDto
    {
        public string PromptInstruction { get; set; }
        public string Description { get; set; }
    }
}

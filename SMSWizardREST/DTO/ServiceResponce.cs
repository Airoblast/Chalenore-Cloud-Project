namespace SMSWizardREST.DTO
{
    public class ServiceResponse_Old<T>
    {
        public T Data { get; set; }
        public bool Success { get; set; } = true;
        public string Message { get; set; } = string.Empty;
    }
}

namespace HeroHubBlazor.Components.Authentication
{
    public class UserSession
    {
        public string Email { get; set; }
        public string? Role { get; set; }
        public string? EntityID { get; set; }
        public string? UserID { get; set; }
        public string? AvatarURL { get; set; }
        public string? Name { get; set; }
        public Boolean? Remember { get; set; }
    }
}

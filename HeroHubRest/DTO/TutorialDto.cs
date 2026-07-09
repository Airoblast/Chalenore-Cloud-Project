using System;
using System.Collections.Generic;

namespace HeroHubRest.DTO
{
    public class TutorialDto
    {
        public int TutorialId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<TutorialSectionDto> Sections { get; set; } = new();
    }

    public class CreateTutorialDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class UpdateTutorialDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class TutorialSectionDto
    {
        public int SectionId { get; set; }
        public int TutorialId { get; set; }
        public string TutorialTitle { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Content { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? VideoUrl { get; set; }
        public int SequenceOrder { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateTutorialSectionDto
    {
        public int TutorialId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Content { get; set; }
        public int SequenceOrder { get; set; }
    }
}

namespace TrenboloneAPI.DTOs
{
    public class TrainerProfileResponseDto
    {

        public int Id{get;set;}
        public int UserId{get;set;}
        public string? Username{get;set;}
        public string?TrainerFullName{get;set;}
        public required string? Bio{get;set;}
        public bool IsOnline{get;set;}
        public List<string> Specializations { get; set; } = new();
        public List<string> Certifications { get; set; } = new();
        public string? ProfileImageUrl{get;set;}

    
    }
}

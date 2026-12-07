namespace TrenboloneAPI.DTOs
{
    public class PagedTrainingAppointmentsResponseDto
    {
        public List<TrainingAppointmentResponseDto> Items { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasMore { get; set; }
    }
}

namespace TenantHub.Dtos
{
    public class ProjectListResponse
    {
        public List<ProjectResponse> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
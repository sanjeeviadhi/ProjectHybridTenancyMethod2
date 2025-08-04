namespace HybridTenancy.Application.Models
{
    public class EmployeeDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        public string Position { get; set; } = null!;
        public DateTime DateOfJoining { get; set; }
        public decimal Salary { get; set; }
    }
}

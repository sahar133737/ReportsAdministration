using System;

namespace VLADIK.Domain
{
    public class Citizen
    {
        public int CitizenId { get; set; }
        public string FullName { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
    }

    public class Employee
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string DepartmentName { get; set; }
        public string PositionName { get; set; }
    }

    public class AppealTopic
    {
        public int TopicId { get; set; }
        public string Name { get; set; }
        public int DefaultDueDays { get; set; }
    }

    public class AppealListItem
    {
        public int AppealId { get; set; }
        public string CitizenFullName { get; set; }
        public string TopicName { get; set; }
        public string AssignedEmployee { get; set; }
        public DateTime ReceivedDate { get; set; }
        public DateTime DueDate { get; set; }
        public string StatusName { get; set; }
        public bool IsOverdue { get; set; }
    }
}

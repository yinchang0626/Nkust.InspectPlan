using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.Inspection.Models
{
    /// <summary>案件：驗屋廠商承接的一次驗屋。同一住宅再次驗屋另建案件。</summary>
    public class Project : AggregateRoot
    {
        public const int CodeMaxLength = 32;
        public const int NameMaxLength = 128;
        public const int AddressMaxLength = 256;
        public const int RemarkMaxLength = 2048;

        /// <summary>擁有此案件的驗屋廠商角色（AspNetRoles.Id）。由登入者決定，不由表單輸入。</summary>
        public string CompanyRoleId { get; private set; } = string.Empty;

        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;
        public string? Address { get; private set; }

        /// <summary>預定驗屋日期，只有日期；不代表實際完成或交付日期。</summary>
        public DateOnly? InspectionDate { get; private set; }

        public string? Remark { get; private set; }

        private Project() { }

        public Project(string companyRoleId, string code, string name)
        {
            CompanyRoleId = Guard.NotBlank(companyRoleId, nameof(companyRoleId), 450);
            Update(code, name, null, null, null);
        }

        public void Update(string code, string name, string? address, DateOnly? inspectionDate, string? remark)
        {
            Code = Guard.NotBlank(code, nameof(code), CodeMaxLength);
            Name = Guard.NotBlank(name, nameof(name), NameMaxLength);
            Address = Guard.MaxLength(address, nameof(address), AddressMaxLength);
            InspectionDate = inspectionDate;
            Remark = Guard.MaxLength(remark, nameof(remark), RemarkMaxLength);
        }
    }
}

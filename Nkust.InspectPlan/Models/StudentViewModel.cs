using System.ComponentModel.DataAnnotations;

namespace Nkust.InspectPlan.Models
{
    public class StudentViewModel
    {
        [Display(Name = "學號")]
        [Required(ErrorMessage = "請輸入學號。")]
        public string No { get; set; } = string.Empty;

        [Display(Name = "姓名")]
        [Required(ErrorMessage = "請輸入姓名。")]
        public string Name { get; set; } = string.Empty;
    }
}

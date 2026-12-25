using System.ComponentModel.DataAnnotations;

namespace AdminDashboard.Models
{
    public class UserRolesViewModel
    {
        public string UserId { get; set; }
        [Required(ErrorMessage = "اسم المستخدم مطلوب.")]
        public string UserName { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsConfirmed { get; set; }
        public List<RoleViewModel> Roles { get; set; }
    }
}

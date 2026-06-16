using System.ComponentModel.DataAnnotations;

namespace WebSiteBanLinhKienMayTinh.Models
{
    public class ReviewViewModel
    {
        public int MaProduct { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn số sao")]
        [Range(1, 5, ErrorMessage = "Đánh giá từ 1 đến 5 sao")]
        [Display(Name = "Số sao")]
        public int DiemDanhGia { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập bình luận")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Bình luận từ 10 đến 1000 ký tự")]
        [Display(Name = "Bình luận")]
        public string NoiDung { get; set; } = string.Empty;
    }
}
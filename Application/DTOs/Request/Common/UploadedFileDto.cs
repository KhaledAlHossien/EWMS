namespace Application.DTOs.Request.Common
{
    /// <summary>ملف مرفوع (يُحوَّل في الـ Controller من IFormFile كي لا تعتمد طبقة Application على ASP.NET)</summary>
    public record UploadedFileDto(string FileName, byte[] Data);
}

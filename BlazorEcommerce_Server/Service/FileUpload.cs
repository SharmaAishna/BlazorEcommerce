using BlazorEcommerce_Server.Service.IService;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorEcommerce_Server.Service
{
    public class FileUpload : IFileUpload
    {
        private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB
        private readonly IWebHostEnvironment _webHostEnvironment;
        public FileUpload(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }
        public bool DeleteFile(string filePath)
        {
            if (File.Exists(_webHostEnvironment.WebRootPath + filePath))
            {
                File.Delete(_webHostEnvironment.WebRootPath + filePath);
                return true;
            }
            return false;
        }

        public async Task<string> UploadFile(IBrowserFile file)
        {
            if (file.Size > MaxFileSize)
            {
                throw new InvalidOperationException("Please select a picture smaller than 10 MB.");
            }
            FileInfo fileInfo = new(file.Name);
            var fileName = Guid.NewGuid().ToString() + fileInfo.Extension;
            var folderDirectory = Path.Combine(_webHostEnvironment.WebRootPath, "images", "product");
            if (!Directory.Exists(folderDirectory))
            {
                Directory.CreateDirectory(folderDirectory);
            }
            var filePath = Path.Combine(folderDirectory, fileName);

            await using FileStream fs = new FileStream(filePath, FileMode.Create);
            await file.OpenReadStream(MaxFileSize).CopyToAsync(fs);
            var fullPath = $"/images/product/{fileName}";
            return fullPath;
        }
    }
}

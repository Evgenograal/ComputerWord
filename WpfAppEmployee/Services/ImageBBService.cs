using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace WpfAppEmployee
{
    class ImageBBService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public ImageBBService(string apiKey)
        {
            _apiKey = apiKey;
            _httpClient = new HttpClient();
        }

        // Загрузка изображения на облачный сервис
        public async Task<string?> UploadImageAsync(string imagePath)
        {
            try
            {
                // Конвертация изображения в base64
                byte[] imageBytes = await System.IO.File.ReadAllBytesAsync(imagePath);
                string base64Image = Convert.ToBase64String(imageBytes);

                // Формироание запроса к API imgbb
                var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("key", _apiKey),
                    new KeyValuePair<string, string>("image", base64Image),
                    new KeyValuePair<string, string>("name", System.IO.Path.GetFileName(imagePath))
                });

                var response = await _httpClient.PostAsync("https://api.imgbb.com/1/upload", content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var json = JsonDocument.Parse(responseString);
                    if (json.RootElement.TryGetProperty("data", out var dataElement) &&
                        dataElement.TryGetProperty("url", out var urlElement))
                    {
                        return urlElement.GetString();
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}");
                return null;
            }
        }

        // Удаление изображения с хостинга
        public async Task DeleteImageAsync(string imageUrl)
        {
            try
            {
                var parts = imageUrl.Split('/');
                if (parts.Length >= 5)
                {
                    string imageId = parts[4];
                    var request = new HttpRequestMessage(HttpMethod.Delete,
                        $"https://api.imgbb.com/1/image/{imageId}?key={_apiKey}");

                    await _httpClient.SendAsync(request);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка удаления изображения: {ex.Message}");
            }
        }
    }
}

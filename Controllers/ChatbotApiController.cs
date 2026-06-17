using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace AspNetMvcApp.Controllers;

[ApiController]
[Route("api/chatbot")]
public class ChatbotApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private static readonly HttpClient _httpClient = new HttpClient();

    public ChatbotApiController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] ChatRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { response = "Tin nhắn không hợp lệ." });
        }

        var userMessage = request.Message.Trim();

        // Check for order lookup query
        var lowercaseMsg = userMessage.ToLower();
        bool isOrderQuery = lowercaseMsg.Contains("đơn hàng") || 
                             lowercaseMsg.Contains("tra cứu đơn") || 
                             lowercaseMsg.Contains("order") || 
                             lowercaseMsg.Contains("đơn #") ||
                             lowercaseMsg.Contains("trạng thái đơn") ||
                             lowercaseMsg.Contains("#");

        if (isOrderQuery)
        {
            var match = System.Text.RegularExpressions.Regex.Match(userMessage, @"(?:#\s*(\d+))|(?:(?:đơn\s*hàng|đơn|order|mã\s*đơn|mã)\s+#?(\d+))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (match.Success)
            {
                string orderIdStr = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
                if (int.TryParse(orderIdStr, out int orderId))
                {
                    var order = await _context.Orders
                        .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                        .FirstOrDefaultAsync(o => o.Id == orderId);

                    if (order != null)
                    {
                        var itemsText = string.Join(", ", order.OrderDetails.Select(od => $"{od.Product?.Name} (x{od.Quantity})"));
                        var statusVn = order.Status switch
                        {
                            "Pending" => "Đang chờ xử lý",
                            "Processing" => "Đang chuẩn bị hàng",
                            "Shipped" => "Đang giao hàng",
                            "Completed" => "Giao thành công",
                            "Cancelled" => "Đã hủy",
                            _ => order.Status
                        };
                        
                        var discountInfo = order.DiscountAmount > 0 ? $" (đã áp dụng voucher {order.VoucherCode} giảm {order.DiscountAmount.ToString("#,##0")} đ)" : "";

                        return Ok(new { response = $"🔍 **Thông tin đơn hàng #{order.Id}:**\n- **Khách hàng:** {order.CustomerName}\n- **Sản phẩm:** {itemsText}\n- **Tổng tiền:** {order.TotalAmount.ToString("#,##0")} đ{discountInfo}\n- **Ngày đặt:** {order.OrderDate.ToString("dd/MM/yyyy HH:mm")}\n- **Trạng thái:** `{statusVn}`" });
                    }
                    else
                    {
                        return Ok(new { response = $"❌ Không tìm thấy đơn hàng #{orderId} trong hệ thống. Vui lòng kiểm tra lại mã số đơn hàng!" });
                    }
                }
            }
            else if (lowercaseMsg.Contains("đơn hàng") || lowercaseMsg.Contains("tra cứu đơn") || lowercaseMsg.Contains("order"))
            {
                return Ok(new { response = "Vui lòng cung cấp mã số đơn hàng của bạn (ví dụ: 'tra cứu đơn hàng #5' hoặc 'đơn hàng #12') để tôi kiểm tra giúp nhé!" });
            }
        }

        // 1. Fetch products context from database
        var products = await _context.Products.Include(p => p.Category).ToListAsync();
        
        // 2. Read Hugging Face Configs
        var apiKey = _configuration["HuggingFace:ApiKey"];
        var modelId = _configuration["HuggingFace:ModelId"] ?? "Qwen/Qwen2.5-7B-Instruct";

        // Check if API Key is not set or still default placeholder
        if (string.IsNullOrEmpty(apiKey) || apiKey == "YOUR_HUGGINGFACE_API_KEY")
        {
            // Fallback immediately
            var fallbackReply = GetLocalFallbackResponse(userMessage, products);
            return Ok(new { response = fallbackReply });
        }

        // 3. Construct Context and Prompt
        var productLines = products.Select(p => 
            $"- Tên: {p.Name} | Danh mục: {(p.Category?.Name ?? "Khác")} | Giá: {p.Price.ToString("#,##0")} đ | Trạng thái: {(p.StockStatus == "InStock" ? "Còn hàng" : p.StockStatus == "LowStock" ? "Sắp hết" : "Hết hàng")} | Mô tả: {p.Description}"
        );
        var productContext = string.Join("\n", productLines);

        var systemPrompt = $"Bạn là trợ lý ảo hỗ trợ khách hàng thân thiện của cửa hàng dụng cụ cầu lông KHA Sport.\n" +
                           $"Dưới đây là danh sách sản phẩm hiện có của cửa hàng:\n{productContext}\n\n" +
                           $"Nhiệm vụ: Trả lời câu hỏi của khách hàng một cách ngắn gọn (tối đa 2-3 câu), thân thiện và chính xác dựa trên danh sách sản phẩm trên. " +
                           $"Nếu khách hàng hỏi về sản phẩm không có hoặc câu hỏi không liên quan, hãy từ chối lịch sự và cho biết bạn chỉ tư vấn sản phẩm thể thao của KHA Sport.\n\n" +
                           $"Khách hàng: {userMessage}\n" +
                           $"Trợ lý ảo:";

        try
        {
            // 4. Send Request to Hugging Face Inference API
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"https://api-inference.huggingface.co/models/{modelId}");
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            
            var payload = new
            {
                inputs = systemPrompt,
                parameters = new
                {
                    max_new_tokens = 250,
                    temperature = 0.5,
                    return_full_text = false
                }
            };
            requestMessage.Content = JsonContent.Create(payload);

            var response = await _httpClient.SendAsync(requestMessage);
            if (response.IsSuccessStatusCode)
            {
                var responseString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(responseString);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
                {
                    var reply = root[0].GetProperty("generated_text").GetString();
                    if (!string.IsNullOrWhiteSpace(reply))
                    {
                        // Clean up potential prefixes if the model ignores return_full_text parameter
                        reply = reply.Replace("Trợ lý ảo:", "").Replace("Trợ lý:", "").Trim();
                        return Ok(new { response = reply });
                    }
                }
            }

            // If API fails (e.g. rate limit, model loading), fall back to local rule-based response
            var localFallback = GetLocalFallbackResponse(userMessage, products);
            return Ok(new { response = localFallback });
        }
        catch (Exception)
        {
            var localFallback = GetLocalFallbackResponse(userMessage, products);
            return Ok(new { response = localFallback });
        }
    }

    private string GetLocalFallbackResponse(string query, List<Product> products)
    {
        query = query.ToLower();

        // Check for specific product keywords
        var matchedProducts = products.Where(p => query.Contains(p.Name.ToLower()) || 
                                                  p.Name.ToLower().Split(' ').Any(word => word.Length > 3 && query.Contains(word))).ToList();

        if (matchedProducts.Any())
        {
            var replies = matchedProducts.Select(p => 
                $"- **{p.Name}** thuộc danh mục *{p.Category?.Name}* đang có giá là **{p.Price.ToString("#,##0")} đ** (Tình trạng: {(p.StockStatus == "InStock" ? "Còn hàng" : "Hết hàng")}). {p.Description}"
            );
            return $"Dưới đây là thông tin về sản phẩm bạn quan tâm:\n" + string.Join("\n", replies);
        }

        // Category keywords
        if (query.Contains("vợt"))
        {
            var rackets = products.Where(p => p.CategoryId == 1).ToList();
            var racketsText = string.Join("\n", rackets.Select(r => $"+ **{r.Name}** - Giá: {r.Price.ToString("#,##0")} đ"));
            return $"Hiện tại KHA Sport đang phân phối các dòng vợt cầu lông cao cấp sau:\n{racketsText}\nBạn muốn tôi tư vấn chi tiết dòng vợt nào ạ?";
        }
        
        if (query.Contains("giày"))
        {
            var shoes = products.Where(p => p.CategoryId == 2).ToList();
            var shoesText = string.Join("\n", shoes.Select(s => $"+ **{s.Name}** - Giá: {s.Price.ToString("#,##0")} đ"));
            return $"Cửa hàng đang có sẵn các mẫu giày cầu lông êm ái, bám sân cực tốt sau:\n{shoesText}\nBạn đi size giày bao nhiêu để tôi check hàng cho bạn?";
        }

        if (query.Contains("phụ kiện") || query.Contains("áo") || query.Contains("cầu") || query.Contains("quấn"))
        {
            var accessories = products.Where(p => p.CategoryId == 3).ToList();
            var accText = string.Join("\n", accessories.Select(a => $"+ **{a.Name}** - Giá: {a.Price.ToString("#,##0")} đ"));
            return $"KHA Sport có đầy đủ phụ kiện và áo thi đấu cho bạn:\n{accText}\nBạn cần mua thêm phụ kiện gì ạ?";
        }

        if (query.Contains("chào") || query.Contains("hello") || query.Contains("hi"))
        {
            return "Xin chào! Tôi là trợ lý ảo của KHA Sport. Tôi có thể giúp gì cho bạn hôm nay? Bạn có thể hỏi tôi về thông tin sản phẩm, giá cả hoặc tình trạng kho hàng nhé!";
        }

        if (query.Contains("địa chỉ") || query.Contains("cửa hàng") || query.Contains("ở đâu") || query.Contains("liên hệ"))
        {
            return "Cửa hàng KHA Sport chuyên cung cấp dụng cụ cầu lông chính hãng. Bạn có thể ghé trực tiếp shop hoặc đặt hàng online trên web để được miễn phí vận chuyển toàn quốc!";
        }

        // Default greeting
        return "Xin chào! Tôi có thể giúp gì cho bạn về các sản phẩm vợt, giày và phụ kiện cầu lông tại KHA Sport không? Hãy thử hỏi tôi về các sản phẩm như 'Yonex Astrox 100 ZZ' hay 'giày Yonex 65Z3' nhé!";
    }
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
}

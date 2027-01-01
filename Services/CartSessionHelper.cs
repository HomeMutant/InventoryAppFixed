using System.Text.Json;

namespace InventoryApp.Services
{
    public class CartItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    public static class CartSessionHelper
    {
        private const string CartKey = "InventoryApp.CartItems";

        public static List<CartItemDto> GetCart(this ISession session)
        {
            var json = session.GetString(CartKey);
            return string.IsNullOrEmpty(json)
                ? new List<CartItemDto>()
                : JsonSerializer.Deserialize<List<CartItemDto>>(json) ?? new List<CartItemDto>();
        }

        public static void SaveCart(this ISession session, List<CartItemDto> items)
        {
            session.SetString(CartKey, JsonSerializer.Serialize(items));
        }

        public static void ClearCart(this ISession session)
        {
            session.Remove(CartKey);
        }
    }
}

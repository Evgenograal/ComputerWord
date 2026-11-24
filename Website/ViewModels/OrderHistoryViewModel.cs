namespace Website.ViewModels
{
    public class OrderHistoryViewModel
    {
        public List<OrderSummaryViewModel> ActiveOrders { get; set; } = new();
        public List<OrderSummaryViewModel> CompletedOrders { get; set; } = new();
    }

    public class OrderSummaryViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = "";
        public string StatusText => GetStatusText(Status);
        public decimal TotalAmount { get; set; }
        public int ItemsCount { get; set; }
        public string BranchName { get; set; } = "";


        private string GetStatusText(string status)
        {
            return status switch
            {
                "Processing" => "В обработке",
                "Ready" => "Готов к выдаче",
                "Shipped" => "В доставке",
                "Completed" => "Выдан клиенту",
                "Cancelled" => "Отменен",
                _ => Status
            };
        } 
    }
}

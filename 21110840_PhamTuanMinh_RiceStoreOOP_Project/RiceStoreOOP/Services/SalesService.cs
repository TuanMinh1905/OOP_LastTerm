using System;
using System.Collections.Generic;
using System.Linq;
using RiceStoreOOP.Core;
using RiceStoreOOP.Domain;

namespace RiceStoreOOP.Services
{
    /// <summary>
    /// Service quản lý bán hàng:
    /// - Có Repository&lt;T&gt; (Generic) để lưu dữ liệu.
    /// - Có event OrderCreated / OrderPaid (delegate + event).
    /// </summary>
    public class SalesService
    {
        // ===== Generic repositories =====
        public Repository<Customer> Customers { get; } = new Repository<Customer>();
        public Repository<Product> Products { get; } = new Repository<Product>();
        public Repository<Order> Orders { get; } = new Repository<Order>();

        // Delegate kiểu custom (để thể hiện "uỷ thác")
        public delegate void OrderLogHandler(string message);

        // Event theo EventHandler<TEventArgs>
        public event EventHandler<OrderCreatedEventArgs> OrderCreated;
        public event EventHandler<OrderPaidEventArgs> OrderPaid;

        // Event dùng delegate custom
        public event OrderLogHandler Log;

        private int _orderCounter = 1;

        public Order CreateOrder(Customer customer, DateTime at)
        {
            var id = $"ORD-{_orderCounter:0000}";
            _orderCounter++;

            var order = new Order(id, customer, at);
            Orders.Add(order);

            Log?.Invoke($"[LOG] Created order {id} for {customer.Id}");
            OrderCreated?.Invoke(this, new OrderCreatedEventArgs(order));

            return order;
        }

        public void PayOrder(Order order)
        {
            order.Pay();

            // Nếu là khách thành viên: cộng điểm (demo: 1 điểm / 100k)
            var store = order.Customer as StoreCustomer;
            if (store != null)
            {
                var add = (int)Math.Floor(order.Total / 100_000m);
                store.AddPoints(add);
                Log?.Invoke($"[LOG] Member points +{add} => total={store.Points}");
            }

            Log?.Invoke($"[LOG] Paid order {order.Id} total={order.Total:n0}");
            OrderPaid?.Invoke(this, new OrderPaidEventArgs(order));
        }

        public void CancelOrder(Order order)
        {
            order.Cancel();
            Log?.Invoke($"[LOG] Cancelled order {order.Id}");
        }

        // ===== LINQ queries (>=6) =====

        /// <summary>
        /// LINQ 1: Lọc đơn theo trạng thái (lambda).
        /// </summary>
        public IEnumerable<Order> OrdersByStatus(OrderStatus status)
            => Orders.All().Where(o => o.Status == status);

        /// <summary>
        /// LINQ 2: Tổng doanh thu (chỉ tính đơn Paid) (lambda).
        /// </summary>
        public decimal TotalRevenuePaid()
            => Orders.All().Where(o => o.Status == OrderStatus.Paid).Sum(o => o.Total);

        /// <summary>
        /// LINQ 3: Top N sản phẩm bán chạy theo số kg (lambda).
        /// </summary>
        public IEnumerable<(string ProductName, int TotalKg)> TopProductsByKg(int n)
        {
            var q =
                Orders.All()
                    .Where(o => o.Status == OrderStatus.Paid)
                    .SelectMany(o => o.Details)
                    .GroupBy(d => d.Product.Name)
                    .Select(g => (ProductName: g.Key, TotalKg: g.Sum(x => x.QuantityKg)))
                    .OrderByDescending(x => x.TotalKg)
                    .Take(n);

            return q;
        }

        /// <summary>
        /// LINQ 4: Danh sách khách hàng có tổng mua > X (lambda).
        /// </summary>
        public IEnumerable<(Customer Customer, decimal TotalSpent)> CustomersSpentMoreThan(decimal threshold)
        {
            var q =
                Orders.All()
                    .Where(o => o.Status == OrderStatus.Paid)
                    .GroupBy(o => o.Customer)
                    .Select(g => (Customer: g.Key, TotalSpent: g.Sum(x => x.Total)))
                    .Where(x => x.TotalSpent > threshold)
                    .OrderByDescending(x => x.TotalSpent);

            return q;
        }

        /// <summary>
        /// LINQ 5: Group đơn theo loại khách (vãng lai vs thành viên) và tính tổng tiền (lambda).
        /// </summary>
        public IEnumerable<(string CustomerType, decimal TotalRevenue)> RevenueByCustomerType()
        {
            var q =
                Orders.All()
                    .Where(o => o.Status == OrderStatus.Paid)
                    .GroupBy(o => o.Customer.GetType().Name)
                    .Select(g => (CustomerType: g.Key, TotalRevenue: g.Sum(x => x.Total)))
                    .OrderByDescending(x => x.TotalRevenue);

            return q;
        }

        /// <summary>
        /// LINQ 6: Join Order – OrderDetail – Product để in báo cáo “bán hàng chi tiết”
        /// (query expression).
        /// </summary>
        public IEnumerable<(string OrderId, string CustomerId, string ProductId, string ProductName, int Kg, decimal LineTotal)>
            DetailSalesReport_QueryExpression()
        {
            var orders = Orders.All();

            // Query expression (theo yêu cầu đề)
            var q =
                from o in orders
                where o.Status == OrderStatus.Paid
                from d in o.Details
                select (OrderId: o.Id,
                        CustomerId: o.Customer.Id,
                        ProductId: d.Product.Id,
                        ProductName: d.Product.Name,
                        Kg: d.QuantityKg,
                        LineTotal: d.LineTotal);

            return q;
        }
    }
}

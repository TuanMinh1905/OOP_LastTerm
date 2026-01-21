using System;
using RiceStoreOOP.Core;

namespace RiceStoreOOP.Domain
{
    /// <summary>
    /// Trừu tượng hoá khách hàng: lớp abstract.
    /// Đa hình: GetDiscountAmount sẽ override ở các lớp con.
    /// </summary>
    public abstract class Customer : IDiscountable
    {
        public string Id { get; }
        public string FullName { get; }

        // protected: Chỉ cho phép các lớp con (như StoreCustomer, WalkInCustomer) gọi constructor này
        protected Customer(string id, string fullName)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException(nameof(fullName));
            Id = id;
            FullName = fullName;
        }

        // bắt buộc các lớp con phải override (đa hình - Polymorphism)
        // Tính số tiền được giảm giá dựa trên loại khách hàng
        // Ví dụ: StoreCustomer có thể giảm 10%, WalkInCustomer giảm 0%
        public abstract decimal GetDiscountAmount(decimal amountBeforeDiscount);

        public override string ToString()
        {
            return $"{Id} - {FullName} ({GetType().Name})";
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using WebApplication2.Models;

namespace WebApplication2.Models.Help
{
    public class ListeCart
    {
        public List<Item> Items { get; private set; }

        public static readonly ListeCart Instance;

        static ListeCart()
        {
            Instance = new ListeCart
            {
                Items = new List<Item>()
            };
        }

        private ListeCart() { }

        public void AddItem(Product prod)
        {
            var existing = Items.FirstOrDefault(i => i.Prod.ProductId == prod.ProductId);
            if (existing != null)
            {
                existing.quantite++;
            }
            else
            {
                Items.Add(new Item(prod) { quantite = 1 });
            }
        }

        public void RemoveItem(Product prod)
        {
            var toRemove = Items.FirstOrDefault(i => i.Prod.ProductId == prod.ProductId);
            if (toRemove != null)
                Items.Remove(toRemove);
        }

        public void SetLessOneItem(Product prod)
        {
            var item = Items.FirstOrDefault(i => i.Prod.ProductId == prod.ProductId);
            if (item == null) return;

            if (item.quantite <= 1)
                RemoveItem(prod);
            else
                item.quantite--;
        }

        public void SetItemQuantity(Product prod, int quantity)
        {
            if (quantity <= 0)
            {
                RemoveItem(prod);
                return;
            }

            var item = Items.FirstOrDefault(i => i.Prod.ProductId == prod.ProductId);
            if (item != null)
                item.quantite = quantity;
        }

        public float GetSubTotal()
        {
            return Items.Sum(i => i.TotalPrice);
        }

        public void Clear() => Items.Clear();
    }
}
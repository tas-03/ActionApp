using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ActionApp
{
    internal class ActionsBought
    {
        public string Id { get; set; } = string.Empty;
        public string? Name { get; set; }   
        public string? Company { get; set; }
        public string? Currency { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal PriceRub { get; set; } = 0;
        public decimal PriceUsd { get; set; }
        public decimal Dynamics { get; set; } = 0;
        public decimal PriceForecast { get; set; } = 0;

    }
}

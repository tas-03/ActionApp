using ActionApp.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ActionApp
{
   public  class ActionsDollars
    {
        public string Id { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Company { get; set; } 
        public string? Currency {  get; set; }
        public decimal PriceRub { get; set; } = 0;
        public decimal PriceUsd { get; set; }
        public decimal PriceTwoDaysAgo { get; set; }
        public decimal PriceYesterday { get; set; }
        public decimal PriceForecast { get; set; } = 0;
        public decimal Dynamics { get; set; } = 0;

    }
}

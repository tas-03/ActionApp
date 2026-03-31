using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace ActionApp
{
    public class DollarDto
    {
        [JsonPropertyName("Valute")]
        public Valute valute {  get; set; } = new Valute();

    }

    public class Valute
    {
        [JsonPropertyName("USD")]
        public USD usd { get; set; } = new USD();
    }
    public class USD
    {
        [JsonPropertyName("value")]
        public decimal Value { get; set; }
    }
}

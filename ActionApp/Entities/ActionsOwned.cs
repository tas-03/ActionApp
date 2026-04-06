using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ActionApp.Entities
{
    public class ActionsOwned
    {
        public int Id { get; set; }
        public required string ActionsId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public virtual ActionEntity ActionEntity { get; set; } = null!;

        public ActionsOwned() { }
        public ActionsOwned(ActionEntity ActionEntity) 
        {
            ActionsOwned Owned = null!;

            Owned.ActionsId = ActionEntity.Id;
        }
    }
}

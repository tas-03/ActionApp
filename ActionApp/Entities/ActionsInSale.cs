namespace ActionApp.Entities;

public class ActionsInSale
{
    public int Id { get; set; }
    public required string ActionsId { get; set; }
    public decimal Price { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow.Date;

    public virtual ActionEntity ActionEntity { get; set; } = null!;

    public ActionsInSale()
    {

    }

    public ActionsInSale (ActionEntity ActionEntity, decimal price)
    {
        ActionsInSale ActionSale = null!;

        ActionSale.ActionsId = ActionEntity.Id;

        ActionSale.Price = price;

    }
}

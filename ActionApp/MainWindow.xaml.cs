using ActionApp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

namespace ActionApp;

public partial class MainWindow : Window
{
    static HttpClient httpClient = new HttpClient();

    private readonly DbContextOptions<ApplicationDbContext> _options;

    public MainWindow()
    {
        InitializeComponent();
        var config = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
        var connectionString = config.GetConnectionString("Default");
        _options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString).Options;
    }

    public async Task Action()
    {
        httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla FIrefox 5.4");

        List<ActionsDto>? dtos = null;
        decimal usd = 0;

        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync("https://www.rbc.ru/quote/v5/ajax/catalog/get-tickers?type=share&sort=blue_chips&limit=200&offset=0");
            string content = await response.Content.ReadAsStringAsync();
            dtos = JsonConvert.DeserializeObject<List<ActionsDto>>(content);

        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}");
        }

        await CreateTableIfNotexist();

        if (dtos != null)
        {
            var entities = MaptoEntity(dtos);
            await AddActions(entities);
            var saleEntities = MaptoActionsInSale(dtos);
            await AddActionsSale(saleEntities);
            usd = await Dollars();
            dataGrid.ItemsSource = GetActionsDollars(usd);
            string formatUsd = usd.ToString("F2");
            textBlock.Text = $"Курс USD: {formatUsd}";
            await RefreshOwnedStocks();
        }

    }

    public async Task CreateTableIfNotexist()
    {
        using var context = new ApplicationDbContext(_options);
        await context.Database.EnsureCreatedAsync();
    }

    public async Task AddActions(List<ActionEntity> entities)
    {
        using var context = new ApplicationDbContext(_options);

        var existingIds = await context.Actions.Select(x => x.Id).ToListAsync();
        var entitiesToAdd = entities.Where(e => !existingIds.Contains(e.Id)).ToList();

        context.Actions.AddRange(entitiesToAdd);
        await context.SaveChangesAsync();


    }
    public List<ActionEntity> MaptoEntity(List<ActionsDto> dtos)
    {
        return dtos.Select(x => new ActionEntity
        {
            Id = x.Id,
            Name = x.Title,
            Company = x.Company?.Title,
            Currency = x.Currency
        }).ToList();
    }

    public List<ActionsInSale> MaptoActionsInSale(List<ActionsDto> dtos)
    {
        return dtos.Select(x => new ActionsInSale
        {
            ActionsId = x.Id,
            Price = x.Price,
        }).ToList();
    }

    public async Task AddActionsSale(List<ActionsInSale> entities)
    {
        using var context = new ApplicationDbContext(_options);
        if (!context.ActionsInSale.Any(e => e.Date == DateTime.UtcNow.Date))
        {
            context.ActionsInSale.AddRange(entities);
        }
        await context.SaveChangesAsync();
    }

    public async Task<decimal> Dollars()
    {
        httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla FIrefox 5.4");

        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync("https://www.cbr-xml-daily.ru/daily_json.js");
            string content = await response.Content.ReadAsStringAsync();
            var dollars = JsonConvert.DeserializeObject<DollarDto>(content);
            return dollars?.valute?.usd?.Value ?? 0;

        }
        catch
        {
            return 0;
        }
    }

    public List<ActionsDollars> GetActionsDollars(decimal usd)
    {
        using var context = new ApplicationDbContext(_options);

        var query = from action in context.Actions
                    join sale in context.ActionsInSale on action.Id equals sale.ActionsId
                    where sale.Date.Date == DateTime.UtcNow.Date
                    let yesterday = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Skip(1)
                        .Select(x => x.Price)
                        .FirstOrDefault() 
                    let twoDaysAgo = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Skip(2)
                        .Select(x => x.Price)
                        .FirstOrDefault() 
                    select new ActionsDollars
                    {
                        Id = action.Id,
                        Name = action.Name,
                        Company = action.Company ,
                        Currency = action.Currency,
                        PriceRub = sale.Price,
                        PriceUsd = usd > 0 ? sale.Price / usd : 0,
                        PriceTwoDaysAgo= twoDaysAgo,               
                        PriceYesterday = yesterday,
                        PriceForecast = 3* sale.Price + CountPriceForecast(yesterday, twoDaysAgo),
                        Dynamics = CountDynamics(yesterday, sale.Price),
                    };
        return query.ToList();
    }

    public static decimal CountDynamics (decimal yesterday, decimal Today)
    {
        return Today - yesterday;
    }


    public static decimal CountPriceForecast(decimal yesterday, decimal twoDaysAgo)
    {
        
        return (twoDaysAgo) - 3 * (yesterday);
    }

    private async void LoadData_Click(object sender, RoutedEventArgs e)
    {
        await Action();

    }

    private async void Sell_Click(object sender, RoutedEventArgs e)
    {
        using var context = new ApplicationDbContext(_options);
        var selectedStock = dataGridOwned.SelectedItem as ActionsBought;

        if (selectedStock == null)
        {
            MessageBox.Show("Пожалуйста, выберите акцию для продажи!");
            return;
        }
        string text = TextBye.Text;
        int number = int.Parse(text);
        var existingStock = await context.ActionsOwned.FirstOrDefaultAsync(x => x.ActionsId == selectedStock.Id);
        var myWallet = await context.Wallet.FirstOrDefaultAsync(x => x.Id == 1);
        if (existingStock != null)
        {
            if (number > existingStock.Quantity)
            {
                MessageBox.Show("У вас не хватает акций ;(");
                return;
            }
            else if(number < existingStock.Quantity)
            {
                existingStock.Quantity -= number;
                if (myWallet != null)
                {
                    myWallet.Amount += number * existingStock.Price;
                }
                
            }
            else if (number == existingStock.Quantity && myWallet!=null)
            {
                myWallet.Amount += number * existingStock.Price;
                context.ActionsOwned.Remove(existingStock);
            }
                
        }
        await context.SaveChangesAsync();
        await RefreshOwnedStocks();
    }
    private async void Bye_Click(object sender, RoutedEventArgs e)
    {
        using var context = new ApplicationDbContext(_options);
        var selectedStock = dataGrid.SelectedItem as ActionsDollars;
        

        if (selectedStock == null)
        {
            MessageBox.Show("Пожалуйста, выберите акцию для покупки!");
            return;
        }
        string text = TextBye.Text;
        int number = int.Parse(text);
        var existingStock = await context.ActionsOwned.FirstOrDefaultAsync(x => x.ActionsId == selectedStock.Id);
        var myWallet = await context.Wallet.FirstOrDefaultAsync(x => x.Id == 1);
        if (existingStock != null)
        {
            if (myWallet == null || number * existingStock.Price > myWallet.Amount)
            {
                MessageBox.Show("У вас не хватает денег ;(");
                return;
            }
            existingStock.Quantity += number;
            myWallet.Amount -= number * existingStock.Price;
        }
        else
        {
            context.ActionsOwned.Add(new ActionsOwned
            {
                ActionsId = selectedStock.Id,
                Quantity = number,
                Price = selectedStock.PriceRub
            });
            if (myWallet != null && number * selectedStock.PriceRub <= myWallet.Amount)
            {
                myWallet.Amount -= number * selectedStock.PriceRub;
            }
            
        }
        await context.SaveChangesAsync();
        await RefreshOwnedStocks();

    }

    private async void AutoBuy_Click(object sender, RoutedEventArgs e)
    {
        var stocks = dataGrid.ItemsSource as List<ActionsDollars>;
        if (stocks == null || stocks.Count == 0)
        {
            MessageBox.Show("Сначала загрузите данные!");
            return;
        }

        var top10 = stocks.OrderByDescending(x => x.PriceForecast).Take(10).ToList();

        using var context = new ApplicationDbContext(_options);
        var myWallet = await context.Wallet.FirstOrDefaultAsync(x => x.Id == 1);
        if (myWallet == null)
        {
            MessageBox.Show("Баланс не найден!");
            return;
        }

        int bought = 0;
        for (int i = 0; i < top10.Count; i++)
        {
            int quantity = 10 - i;
            var stock = top10[i];
            decimal totalCost = quantity * stock.PriceRub;

            if (myWallet.Amount < totalCost)
                continue;

            var existingStock = await context.ActionsOwned.FirstOrDefaultAsync(x => x.ActionsId == stock.Id);
            if (existingStock != null)
            {
                existingStock.Quantity += quantity;
            }
            else
            {
                context.ActionsOwned.Add(new ActionsOwned
                {
                    ActionsId = stock.Id,
                    Quantity = quantity,
                    Price = stock.PriceRub
                });
            }
            myWallet.Amount -= totalCost;
            bought++;
        }

        await context.SaveChangesAsync();
        await RefreshOwnedStocks();
        MessageBox.Show($"Автопокупка завершена. Куплено позиций: {bought} из 10.");
    }

    private async void AutoSell_Click(object sender, RoutedEventArgs e)
    {
        var stocks = dataGridOwned.ItemsSource as List<ActionsBought>;
        if (stocks == null || stocks.Count == 0)
        {
            MessageBox.Show("Нет акций в портфеле!");
            return;
        }

        var toSell = stocks.Where(x => x.Dynamics < 0)
                           .OrderBy(x => x.PriceForecast)
                           .ToList();

        if (toSell.Count == 0)
        {
            MessageBox.Show("Нет дешевеющих акций для продажи.");
            return;
        }

        using var context = new ApplicationDbContext(_options);
        var myWallet = await context.Wallet.FirstOrDefaultAsync(x => x.Id == 1);

        int soldCount = 0;
        foreach (var stock in toSell)
        {
            int sellQuantity = (int)Math.Ceiling(stock.Quantity / 2.0);
            var existingStock = await context.ActionsOwned.FirstOrDefaultAsync(x => x.ActionsId == stock.Id);
            if (existingStock == null) continue;

            if (sellQuantity >= existingStock.Quantity)
            {
                if (myWallet != null)
                    myWallet.Amount += existingStock.Quantity * existingStock.Price;
                context.ActionsOwned.Remove(existingStock);
            }
            else
            {
                existingStock.Quantity -= sellQuantity;
                if (myWallet != null)
                    myWallet.Amount += sellQuantity * existingStock.Price;
            }
            soldCount++;
        }

        await context.SaveChangesAsync();
        await RefreshOwnedStocks();
        MessageBox.Show($"Автопродажа завершена. Продано позиций: {soldCount}.");
    }

    private async Task RefreshOwnedStocks()
    {
        using var context = new ApplicationDbContext(_options);
        var ownedStocks = await context.ActionsOwned.ToListAsync();
        var wal = await context.Wallet.FirstOrDefaultAsync();
        var usd = await Dollars();
        var query = from action in context.Actions
                    join sale in context.ActionsInSale on action.Id equals sale.ActionsId
                    join owned in context.ActionsOwned on action.Id equals owned.ActionsId
                    where sale.Date == DateTime.UtcNow.Date
                    let yesterday = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Skip(1)
                        .Select(x => x.Price)
                        .FirstOrDefault()
                    let twoDaysAgo = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Skip(2)
                        .Select(x => x.Price)
                        .FirstOrDefault()
                    select new ActionsBought
                    {
                        Id = action.Id,
                        Name = action.Name,
                        Company = action.Company,
                        Currency = action.Currency,
                        Price = owned.Price,
                        Quantity = owned.Quantity,
                        PriceRub = sale.Price,
                        PriceUsd = sale.Price / usd,
                        Dynamics = sale.Price - owned.Price,
                        PriceForecast = 3 * sale.Price + CountPriceForecast(yesterday, twoDaysAgo),
                    };
        dataGridOwned.ItemsSource = query.ToList();
        if (wal == null)
        {
            MessageBox.Show("Сорри, баланса не существует -_-");
        }
        else
        {
            string formateWal = wal.Amount.ToString("F2");
            textBlock2.Text = $"Баланс: {formateWal}";
        }
    }
}
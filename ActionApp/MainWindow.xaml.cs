using ActionApp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System.Net.Http;
using System.Windows;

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
            textBlock.Text = $"Курс USD: {usd}";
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
                    let yesterday = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Select(x => x.Price)
                        .FirstOrDefault() 
                    let twoDaysAgo = context.ActionsInSale
                        .Where(x => x.ActionsId == action.Id)
                        .OrderBy(x => Math.Abs((x.Date.Date - DateTime.UtcNow.Date).TotalDays))
                        .Skip(1)
                        .Select(x => x.Price)
                        .FirstOrDefault() 
                    select new ActionsDollars
                    {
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
        return yesterday - Today;
    }


    public static decimal CountPriceForecast(decimal yesterday, decimal twoDaysAgo)
    {
        
        return (twoDaysAgo) - 3 * (yesterday);
    }

    private async void LoadData_Click(object sender, RoutedEventArgs e)
    {
        await Action();

    }
}
using System.Collections.Frozen;
using Microsoft.AspNetCore.Components;

namespace OrangeFilters.Analytics.Reports;

/// <summary>
/// The language of the screens. The screens are written in Russian for the console; the store owner's tab (task 5.4) shows
/// them in English. A text is looked up by its Russian words; anything without an entry (store data: facets, terms,
/// categories) is shown as it is.
/// </summary>
public sealed class ReportText
{
    public static readonly ReportText Russian = new(FrozenDictionary<string, string>.Empty);

    public static readonly ReportText English = new(new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // header and tables
        ["режим"] = "mode",
        ["дн."] = "days",
        ["Нет данных за этот период."] = "No data for this period.",
        ["Выгрузить в CSV"] = "Download CSV",
        // overview
        ["Обзор"] = "Overview",
        ["Показы списков по дням"] = "List views by day",
        ["Тупики по дням"] = "Dead ends by day",
        ["По дням"] = "By day",
        ["День"] = "Day",
        ["Показы списков"] = "List views",
        ["Сессии с фильтром"] = "Sessions with a filter",
        ["Тупики (ноль товаров)"] = "Dead ends (no products)",
        ["Доля тупиков"] = "Dead-end share",
        ["Уходы без перехода после фильтра"] = "Left without opening a product after filtering",
        ["Переходы в товар"] = "Product clicks",
        ["Поиски"] = "Searches",
        ["Поиски без результатов"] = "Searches with no results",
        // filters
        ["Фильтры"] = "Filters",
        ["Категория:"] = "Category:",
        ["все"] = "all",
        ["Не используются"] = "Not used",
        ["Все отмеченные фасеты кто-то выбирал за этот период."] = "Every facet you show was chosen by someone in this period.",
        ["Эти фасеты показаны в магазине, но за период их не выбрал никто. Их можно скрыть в настройках фильтра."] =
            "These facets are shown in your store, but nobody chose them in this period. You can hide them in the filter settings.",
        ["Фасет"] = "Facet",
        ["Значение"] = "Value",
        ["Выборов"] = "Selected",
        ["Снятий"] = "Removed",
        ["Быстрых снятий"] = "Quickly removed",
        ["Тупиков"] = "Dead ends",
        ["Переходов в товар после выбора"] = "Product clicks after selecting",
        // dead ends
        ["Тупики"] = "Dead ends",
        ["Сочетания фильтров, после которых не осталось товаров"] = "Filter combinations that left no products",
        ["Сочетания, после которых ушли, не открыв товар"] = "Combinations shoppers left without opening a product",
        ["Сочетание фильтров"] = "Filter combination",
        ["Показов с нулём товаров"] = "Views with no products",
        ["Уходов без перехода"] = "Left without a product click",
        // search
        ["Поиск"] = "Search",
        ["Без результатов"] = "No results",
        ["Все запросы что-то нашли."] = "Every search found something.",
        ["Все запросы"] = "All searches",
        ["Запрос"] = "Search term",
        ["Поисков"] = "Searches",
        ["Исправлено"] = "Corrected",
    }.ToFrozenDictionary(StringComparer.Ordinal));

    private readonly FrozenDictionary<string, string> words;

    private ReportText(FrozenDictionary<string, string> words) => this.words = words;

    public string this[string russian] => words.TryGetValue(russian, out var text) ? text : russian;
}

/// <summary>A screen part that shows its words in the language its host gives (Russian when none is given).</summary>
public abstract class ReportComponent : ComponentBase
{
    [CascadingParameter]
    public ReportText? Text { get; set; }

    protected string T(string russian) => (Text ?? ReportText.Russian)[russian];
}

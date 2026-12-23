using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Radzen.Blazor.Tests
{
    public class DataFilterFilterPropertyTests
    {
        public class Item
        {
            public string Name { get; set; }
            public string Code { get; set; }
            public string City { get; set; }
        }

        [Theory]
        [InlineData(nameof(Item.Name), nameof(Item.City), null)]
        [InlineData(nameof(Item.City), nameof(Item.Name), nameof(Item.Code))]
        public async Task DataFilter_SwitchingProperty_UsesItsFilterProperty(string from, string to, string expected)
        {
            using var ctx = new TestContext();
            ctx.JSInterop.Mode = JSRuntimeMode.Loose;

            var component = ctx.RenderComponent<RadzenDataFilter<Item>>(parameters => parameters.Add<RenderFragment>(p => p.Properties, builder =>
            {
                builder.OpenComponent<RadzenDataFilterProperty<Item>>(0);
                builder.AddAttribute(1, "Property", nameof(Item.Name));
                builder.AddAttribute(2, "FilterProperty", nameof(Item.Code));
                builder.CloseComponent();
                builder.OpenComponent<RadzenDataFilterProperty<Item>>(3);
                builder.AddAttribute(4, "Property", nameof(Item.City));
                builder.CloseComponent();
            }));

            await component.InvokeAsync(() => component.Instance.AddFilter(new CompositeFilterDescriptor { Property = from, FilterOperator = FilterOperator.Equals }));
            component.Render();

            var item = component.FindComponent<RadzenDataFilterItem<Item>>();
            var dropDown = item.FindComponent<RadzenDropDown<string>>();
            await component.InvokeAsync(() => dropDown.Instance.Change.InvokeAsync(to));

            Assert.Equal(expected, item.Instance.Filter.FilterProperty);
        }
    }
}

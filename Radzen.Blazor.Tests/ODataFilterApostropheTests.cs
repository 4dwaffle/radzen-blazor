using System.Collections.Generic;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Radzen.Blazor.Tests
{
    public class ODataFilterApostropheTests
    {
        public class Person
        {
            public string Name { get; set; }
        }

        [Theory]
        [InlineData(FilterOperator.Equals)]
        [InlineData(FilterOperator.Contains)]
        public void FilterDescriptor_EscapesApostrophes(FilterOperator filterOperator)
        {
            var filter = new[] { new CompositeFilterDescriptor { Property = nameof(Person.Name), FilterValue = "O'Brien", FilterOperator = filterOperator } }
                .ToODataFilterString<Person>();

            Assert.Contains("'O''Brien'", filter);
        }

        [Theory]
        [InlineData(FilterOperator.Equals)]
        [InlineData(FilterOperator.Contains)]
        public void DataGridColumn_EscapesApostrophes(FilterOperator filterOperator)
        {
            Assert.Contains("'O''Brien'", GetColumnFilter("O'Brien", filterOperator, typeof(string)));
        }

        [Fact]
        public void DataGridColumn_EscapesApostrophesInLists()
        {
            Assert.Contains("('O''Brien','Smith')", GetColumnFilter(new[] { "O'Brien", "Smith" }, FilterOperator.Contains, typeof(IEnumerable<string>)));
        }

        private static string GetColumnFilter(object value, FilterOperator filterOperator, System.Type type)
        {
            using var ctx = new TestContext();
            ctx.JSInterop.Mode = JSRuntimeMode.Loose;

            var component = ctx.RenderComponent<RadzenDataGrid<Person>>(parameters =>
            {
                parameters.Add<IEnumerable<Person>>(p => p.Data, new List<Person>().AsODataEnumerable());
                parameters.Add(p => p.AllowFiltering, true);
                parameters.Add<RenderFragment>(p => p.Columns, builder =>
                {
                    builder.OpenComponent<RadzenDataGridColumn<Person>>(0);
                    builder.AddAttribute(1, "Property", nameof(Person.Name));
                    builder.AddAttribute(2, "Type", type);
                    builder.AddAttribute(3, "FilterValue", value);
                    builder.AddAttribute(4, "FilterOperator", filterOperator);
                    builder.CloseComponent();
                });
            });

            return component.FindComponent<RadzenDataGridColumn<Person>>().Instance.GetColumnODataFilter();
        }
    }
}

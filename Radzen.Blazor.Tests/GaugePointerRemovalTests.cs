using System;
using System.Linq;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;
using static Radzen.Blazor.Tests.ChartTestHelper;

namespace Radzen.Blazor.Tests
{
    public class GaugePointerRemovalTests
    {
        public class Host : ComponentBase
        {
            [Parameter] public Type Gauge { get; set; }
            [Parameter] public Type Scale { get; set; }
            [Parameter] public Type Pointer { get; set; }
            [Parameter] public bool ShowSecond { get; set; } = true;

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent(0, Gauge);
                builder.AddAttribute(1, "Style", "width: 300px; height: 200px");
                builder.AddAttribute(2, "ChildContent", (RenderFragment)(gauge =>
                {
                    gauge.OpenComponent(0, Scale);
                    gauge.AddAttribute(1, "ChildContent", (RenderFragment)(scale =>
                    {
                        scale.OpenComponent(0, Pointer);
                        scale.AddAttribute(1, "Value", 11d);
                        scale.CloseComponent();

                        if (ShowSecond)
                        {
                            scale.OpenComponent(2, Pointer);
                            scale.AddAttribute(3, "Value", 22d);
                            scale.CloseComponent();
                        }
                    }));
                    gauge.CloseComponent();
                }));
                builder.CloseComponent();
            }
        }

        [Theory]
        [InlineData(typeof(RadzenArcGauge), typeof(RadzenArcGaugeScale), typeof(RadzenArcGaugeScaleValue), ".rz-arc-gauge-value")]
        [InlineData(typeof(RadzenRadialGauge), typeof(RadzenRadialGaugeScale), typeof(RadzenRadialGaugeScalePointer), ".rz-gauge-value")]
        public void Gauge_RemovesValueOfRemovedPointer(Type gauge, Type scale, Type pointer, string selector)
        {
            using var ctx = CreateChartContext();

            var component = ctx.RenderComponent<Host>(parameters =>
            {
                parameters.Add(p => p.Gauge, gauge);
                parameters.Add(p => p.Scale, scale);
                parameters.Add(p => p.Pointer, pointer);
            });

            Assert.Equal(new[] { "11", "22" }, component.FindAll(selector).Select(value => value.TextContent.Trim()));

            component.SetParametersAndRender(parameters => parameters.Add(p => p.ShowSecond, false));

            Assert.Equal(new[] { "11" }, component.FindAll(selector).Select(value => value.TextContent.Trim()));
        }
    }
}

using DrinkItClone.Core;
using Xunit;

namespace DrinkItClone.Core.Tests;

public class CartTests : IDisposable
{
    public CartTests() => Cart.Clear();
    public void Dispose() => Cart.Clear();

    [Fact]
    public void Add_SameNameSizeAndModifiers_MergesQuantity()
    {
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Assert.Single(Cart.Items);
        Assert.Equal(2, Cart.Items[0].Quantity);
        Assert.Equal(20m, Cart.Total);
    }

    [Fact]
    public void Add_DifferentModifiers_CreatesSeparateLines()
    {
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Cart.Add("Latte", "M", 12.15m, "x.png", ["vanilla", "caramel"]);
        Assert.Equal(2, Cart.Items.Count);
    }

    [Fact]
    public void Add_NoModifiers_DefaultsEmpty()
    {
        Cart.Add("Latte", "M", 10m, "x.png");
        Assert.Empty(Cart.Items[0].Modifiers);
    }

    [Fact]
    public void SetQuantity_Zero_RemovesLine()
    {
        Cart.Add("Latte", "M", 10m, "x.png");
        Cart.SetQuantity(Cart.Items[0], 0);
        Assert.Empty(Cart.Items);
    }
}

using System.Globalization;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.Helpers;

public static class ViewHelpers
{
    /// <summary>Formats a price the same way on every server (e.g. $1,250.00).</summary>
    public static string ToMoney(this decimal value) =>
        "$" + value.ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>Bootstrap/custom CSS class used for status badges.</summary>
    public static string ToBadgeClass(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "st-pending",
        OrderStatus.Confirmed => "st-confirmed",
        OrderStatus.Processing => "st-processing",
        OrderStatus.Shipped => "st-shipped",
        OrderStatus.Delivered => "st-delivered",
        OrderStatus.Cancelled => "st-cancelled",
        _ => "st-pending"
    };

    public static string ToBadgeClass(this PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "st-delivered",
        PaymentStatus.Cancelled => "st-cancelled",
        _ => "st-pending"
    };

    public static string ToDisplay(this DateTime utc) =>
        utc.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    public static string ToDay(this DateTime utc) =>
        utc.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
}

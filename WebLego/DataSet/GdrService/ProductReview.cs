using System;
using System.Collections.Generic;

namespace WebLego.DataSet.GdrService;

public partial class ProductReview
{
    public int ReviewId { get; set; }

    public int UserId { get; set; }

    public int ProductId { get; set; }

    public int? OrderId { get; set; }

    public int? Rating { get; set; }

    public string? Comment { get; set; }

    public string? ImageUrl { get; set; }

    public DateTime? CreatedAt { get; set; }

    public bool? IsFlagged { get; set; }

    public string? ReviewStatus { get; set; }

    public string? AdminReply { get; set; }

    public DateTime? AdminReplyAt { get; set; }

    public virtual Order? Order { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

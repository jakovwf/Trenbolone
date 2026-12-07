namespace TrenboloneAPI.DTOs
{
    public class AdminBusinessStatsDto
    {
        public List<AdminTopProductDto> TopProducts { get; set; } = [];
        public List<AdminTopMembershipDto> TopMemberships { get; set; } = [];
        public AdminRevenueBreakdownDto RevenueBreakdown { get; set; } = new();
        public AdminMembershipRenewalsDto MembershipRenewals { get; set; } = new();
        public List<AdminMembershipDistributionDto> MembershipDistribution { get; set; } = [];
    }

    public class AdminTopProductDto
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public double Revenue { get; set; }
    }

    public class AdminTopMembershipDto
    {
        public int MembershipId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public double Revenue { get; set; }
    }

    public class AdminRevenueBreakdownDto
    {
        public double ProductRevenue { get; set; }
        public double MembershipRevenue { get; set; }
        public double ProductRevenuePercent { get; set; }
        public double MembershipRevenuePercent { get; set; }
    }

    public class AdminMembershipRenewalsDto
    {
        public int RenewedThisMonth { get; set; }
        public int NotRenewedThisMonth { get; set; }
    }

    public class AdminMembershipDistributionDto
    {
        public int MembershipId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int ActiveUsers { get; set; }
        public double Percent { get; set; }
    }
}


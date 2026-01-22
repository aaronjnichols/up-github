namespace UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels
{
    public class Project
    {
        public required string ProjectName { get; set; }
        public required string TaskName { get; set; }
        public required string ProjectNumber { get; set; }
        public required string TaskNumber { get; set; }
        public required string Org { get; set; }
        public required string Stage { get; set; }
        public required string Status { get; set; }
        public required string StatusReason { get; set; }
        public required string Client { get; set; }
        public required string ClientName { get; set; }
        public required string TaskManager { get; set; }
        public required string TaskManagerFirstName { get; set; }
        public required string TaskManagerLastName { get; set; }
        public decimal BilledJTD { get; set; }
        public decimal UnbilledJTD { get; set; }
        public decimal ARJobToDate { get; set; }
        public required string PrimaryContactID { get; set; }
        public required string PrimaryContactFirstName { get; set; }
        public required string PrimaryContactLastName { get; set; }
        public required string ProjectType { get; set; }
        public required string PrimaryService { get; set; }
        public required string ProposalNumber { get; set; }
        public decimal Fee { get; set; }
        public required string FeeTypeAbbr { get; set; }
        public required string FeeType { get; set; }
        public decimal Retainer { get; set; }
        public DateTime? ContractProposalDate { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? CreateDate { get; set; }
        public decimal Longitude { get; set; }
        public decimal Latitude { get; set; }
        public decimal LtotHrs { get; set; }
        public decimal LtotBill { get; set; }
        public decimal EtotAmt_Direct { get; set; }
        public decimal EtotAmt_Reimb { get; set; }
        public decimal EtotBill_Direct { get; set; }
        public decimal EtotBill_Reimb { get; set; }
        public decimal BillJTD { get; set; }
        public decimal ArJTD { get; set; }
        public decimal RecdJTD { get; set; }
        public decimal RevJTD { get; set; }
        public decimal VarAmt { get; set; }
        public decimal BudgetSpent { get; set; }
        public decimal OverBudgetAmount { get; set; }
        public decimal PercentBudgetUsed { get; set; }
        public decimal TotalContractAmount { get; set; }
        public decimal TotalBudgetSpent { get; set; }
        public decimal TotalBudgetRemaining { get; set; }
    }
}

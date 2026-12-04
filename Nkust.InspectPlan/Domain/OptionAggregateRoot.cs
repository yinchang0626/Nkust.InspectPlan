namespace Nkust.InspectPlan.Domain
{
    /// <summary>只有代碼與名稱的共用選項（缺失定義、區域）。</summary>
    public abstract class OptionAggregateRoot : AggregateRoot
    {
        public const int CodeMaxLength = 32;
        public const int NameMaxLength = 128;

        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;

        protected OptionAggregateRoot() { }

        protected OptionAggregateRoot(string code, string name)
        {
            Update(code, name);
        }

        public void Update(string code, string name)
        {
            Code = Guard.NotBlank(code, nameof(code), CodeMaxLength);
            Name = Guard.NotBlank(name, nameof(name), NameMaxLength);
        }
    }
}

using Common.Utility.Comparers.Transactions;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Trans;

namespace StoreUI.Pages.Pages.Transaction.Item;

public partial class TransactionItemModifierSection : ComponentBase
{
    #region Parameters
    
    private List<TransactionItemOptionModel> _transactionItemOptions = [];
    
    private readonly TransactionItemOptionModelComparer _comparer = new();
    [Parameter] public List<TransactionItemOptionModel> TransactionItemOptions { get; set; } = [];

    private List<ModifierGroup> ModifierGroups { get; set; } = [];

    #endregion  

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        if (_transactionItemOptions.SequenceEqual(TransactionItemOptions, comparer: _comparer))
            return;
        
        _transactionItemOptions = TransactionItemOptions.ToList();

        ModifierGroups = TransactionItemOptions
            .GroupBy(o => new { o.ModifierGroupId, o.ModifierGroupName })

            //ModifierGroup
            .Select(g => new ModifierGroup
            {
                Id = g.Key.ModifierGroupId,
                Name = g.Key.ModifierGroupName,

                //Modifiers
                Modifiers = g
                    .GroupBy(o => new { o.ModifierId, o.ModifierName })
                    .Select(mg => new Modifier
                    {
                        Id = mg.Key.ModifierId,
                        Name = mg.Key.ModifierName,

                        //Options
                        Options = mg
                            .Select(o => new ItemOptions
                            {
                                Id = o.OptionId,
                                Name = o.OptionName,
                                Price = o.Price,
                                TextValue = o.TextValue
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .ToList();
    }

    #region Models

    private sealed class ItemOptions
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string TextValue { get; set; } = string.Empty;
    }

    private sealed class Modifier
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public List<ItemOptions> Options { get; init; } = [];
    }

    private sealed class ModifierGroup
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public List<Modifier> Modifiers { get; init; } = [];
    }

    #endregion
}
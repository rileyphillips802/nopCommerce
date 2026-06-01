using FluentMigrator;
using Newtonsoft.Json;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Orders;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;

namespace Nop.Plugin.Payments.Manual.Migrations;

[NopMigration("2026-05-27 12:41:53:1677555", "Payments.Manual. Move \"credit card info\" fields into generic attributes")]
public class OrderMigration : Migration
{
    #region Fields

    private readonly INopDataProvider _dataProvider;
    private readonly IRepository<OrderForMigration> _orderRepository;

    #endregion

    #region Ctor

    public OrderMigration(INopDataProvider dataProvider, IRepository<OrderForMigration> orderRepository)
    {
        _dataProvider = dataProvider;
        _orderRepository = orderRepository;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Collect the UP migration expressions
    /// </summary>
    public override void Up()
    {
        //#8169
        if (!Schema.Table(nameof(Order)).Column("AllowStoringCreditCardNumber").Exists())
            return;

        var page = 0;
        const int pageSize = 500;

        while (true)
        {
            var orders = _orderRepository.Table.Where(o =>
                    o.CardType != string.Empty || o.CardName != string.Empty || o.CardNumber != string.Empty ||
                    o.MaskedCreditCardNumber != string.Empty || o.CardCvv2 != string.Empty ||
                    o.CardExpirationMonth != string.Empty || o.CardExpirationYear != string.Empty)
                .Skip(pageSize * page++)
                .Take(pageSize);

            if (!orders.Any())
                break;

            var attributes = orders.Select(order => new GenericAttribute
            {
                EntityId = order.Id,
                KeyGroup = nameof(Order),
                Key = "CreditCardInfo",
                Value = JsonConvert.SerializeObject(new CreditCardInfo
                {
                    CardType = order.CardType,
                    CardName = order.CardName,
                    CardNumber = order.CardNumber,
                    MaskedCreditCardNumber = order.MaskedCreditCardNumber,
                    CardCvv2 = order.CardCvv2,
                    CardExpirationMonth = order.CardExpirationMonth,
                    CardExpirationYear = order.CardExpirationYear
                }),
                StoreId = order.StoreId,
                CreatedOrUpdatedDateUTC = DateTime.UtcNow
            });

            _dataProvider.BulkInsertEntities(attributes);
        }
    }

    /// <summary>Collects the DOWN migration expressions</summary>
    public override void Down()
    {
        //add the downgrade logic if necessary 
    }

    #endregion

    #region Nestead classes

    /// <summary>
    /// Represents an order with extra properties
    /// </summary>
    public partial class OrderForMigration : Order
    {
        #region Properties

        /// <summary>
        /// Gets or sets the card type
        /// </summary>
        public new string CardType { get; set; }

        /// <summary>
        /// Gets or sets the card name
        /// </summary>
        public new string CardName { get; set; }

        /// <summary>
        /// Gets or sets the card number
        /// </summary>
        public new string CardNumber { get; set; }

        /// <summary>
        /// Gets or sets the masked credit card number
        /// </summary>
        public new string MaskedCreditCardNumber { get; set; }

        /// <summary>
        /// Gets or sets the card CVV2
        /// </summary>
        public new string CardCvv2 { get; set; }

        /// <summary>
        /// Gets or sets the card expiration month
        /// </summary>
        public new string CardExpirationMonth { get; set; }

        /// <summary>
        /// Gets or sets the card expiration year
        /// </summary>
        public new string CardExpirationYear { get; set; }

        #endregion
    }

    /// <summary>
    /// Plugin table naming compatibility
    /// </summary>
    public class PaymentsManualNameCompatibility : INameCompatibility
    {
        /// <summary>
        /// Gets table name for mapping with the type
        /// </summary>
        public Dictionary<Type, string> TableNames => new() { { typeof(OrderForMigration), "Order" } };

        /// <summary>
        ///  Gets column name for mapping with the entity's property and type
        /// </summary>
        public Dictionary<(Type, string), string> ColumnName => new();
    }

    #endregion
}
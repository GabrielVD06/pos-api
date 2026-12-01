namespace Pos.Infrastructure.Persistence.Seeding;

/// <summary>Stable ids for pharmacy and clothing demo tenants.</summary>
internal static class RetailExtraSeedIds
{
    public static class Pharmacy
    {
        public const string Slug = "demo-farmacia";
        public const string Name = "Farmacia Demo";
        public const string ManagerEmail = "manager@demo-farmacia.local";
        public const string CashierEmail = "cajero@demo-farmacia.local";

        public static readonly Guid TenantId = Guid.Parse("b1000001-0001-4001-8001-000000000101");
        public static readonly Guid AdministratorRoleId = Guid.Parse("b1000002-0002-4002-8002-000000000102");
        public static readonly Guid ManagerRoleId = Guid.Parse("b1000003-0003-4003-8003-000000000103");
        public static readonly Guid WaitressRoleId = Guid.Parse("b1000004-0004-4004-8004-000000000104");
        public static readonly Guid CashierRoleId = Guid.Parse("b1000005-0005-4005-8005-000000000105");
        public static readonly Guid OwnerTenantUserId = Guid.Parse("b1000006-0006-4006-8006-000000000106");
        public static readonly Guid ManagerUserId = Guid.Parse("b1000007-0007-4007-8007-000000000107");
        public static readonly Guid ManagerTenantUserId = Guid.Parse("b1000008-0008-4008-8008-000000000108");
        public static readonly Guid CashierUserId = Guid.Parse("b1000009-0009-4009-8009-000000000109");
        public static readonly Guid CashierTenantUserId = Guid.Parse("b100000a-0010-4010-8010-00000000010a");
        public static readonly Guid OpenShiftId = Guid.Parse("b100000b-0011-4011-8011-00000000010b");

        public static readonly Guid[] ProductTypeIds =
        [
            Guid.Parse("b2000001-0001-4001-8001-000000000201"),
            Guid.Parse("b2000002-0002-4002-8002-000000000202"),
            Guid.Parse("b2000003-0003-4003-8003-000000000203"),
            Guid.Parse("b2000004-0004-4004-8004-000000000204"),
            Guid.Parse("b2000005-0005-4005-8005-000000000205"),
            Guid.Parse("b2000006-0006-4006-8006-000000000206"),
        ];

        public static readonly Guid[] ProductIds =
        [
            Guid.Parse("b3000001-0001-4001-8001-000000000301"),
            Guid.Parse("b3000002-0002-4002-8002-000000000302"),
            Guid.Parse("b3000003-0003-4003-8003-000000000303"),
            Guid.Parse("b3000004-0004-4004-8004-000000000304"),
            Guid.Parse("b3000005-0005-4005-8005-000000000305"),
            Guid.Parse("b3000006-0006-4006-8006-000000000306"),
            Guid.Parse("b3000007-0007-4007-8007-000000000307"),
            Guid.Parse("b3000008-0008-4008-8008-000000000308"),
            Guid.Parse("b3000009-0009-4009-8009-000000000309"),
            Guid.Parse("b300000a-0010-4010-8010-00000000030a"),
            Guid.Parse("b300000b-0011-4011-8011-00000000030b"),
            Guid.Parse("b300000c-0012-4012-8012-00000000030c"),
        ];

        public static readonly Guid[] ProviderIds =
        [
            Guid.Parse("b4000001-0001-4001-8001-000000000401"),
            Guid.Parse("b4000002-0002-4002-8002-000000000402"),
            Guid.Parse("b4000003-0003-4003-8003-000000000403"),
        ];

        public static readonly Guid[] CustomerIds =
        [
            Guid.Parse("b5000001-0001-4001-8001-000000000501"),
            Guid.Parse("b5000002-0002-4002-8002-000000000502"),
            Guid.Parse("b5000003-0003-4003-8003-000000000503"),
        ];

        public static readonly Guid[] PurchaseIds =
        [
            Guid.Parse("b6000001-0001-4001-8001-000000000601"),
            Guid.Parse("b6000002-0002-4002-8002-000000000602"),
        ];
    }

    public static class Clothing
    {
        public const string Slug = "demo-ropa";
        public const string Name = "Boutique Demo";
        public const string ManagerEmail = "manager@demo-ropa.local";
        public const string CashierEmail = "cajero@demo-ropa.local";

        public static readonly Guid TenantId = Guid.Parse("c1000001-0001-4001-8001-000000000201");
        public static readonly Guid AdministratorRoleId = Guid.Parse("c1000002-0002-4002-8002-000000000202");
        public static readonly Guid ManagerRoleId = Guid.Parse("c1000003-0003-4003-8003-000000000203");
        public static readonly Guid WaitressRoleId = Guid.Parse("c1000004-0004-4004-8004-000000000204");
        public static readonly Guid CashierRoleId = Guid.Parse("c1000005-0005-4005-8005-000000000205");
        public static readonly Guid OwnerTenantUserId = Guid.Parse("c1000006-0006-4006-8006-000000000206");
        public static readonly Guid ManagerUserId = Guid.Parse("c1000007-0007-4007-8007-000000000207");
        public static readonly Guid ManagerTenantUserId = Guid.Parse("c1000008-0008-4008-8008-000000000208");
        public static readonly Guid CashierUserId = Guid.Parse("c1000009-0009-4009-8009-000000000209");
        public static readonly Guid CashierTenantUserId = Guid.Parse("c100000a-0010-4010-8010-00000000020a");
        public static readonly Guid OpenShiftId = Guid.Parse("c100000b-0011-4011-8011-00000000020b");

        public static readonly Guid[] ProductTypeIds =
        [
            Guid.Parse("c2000001-0001-4001-8001-000000000301"),
            Guid.Parse("c2000002-0002-4002-8002-000000000302"),
            Guid.Parse("c2000003-0003-4003-8003-000000000303"),
            Guid.Parse("c2000004-0004-4004-8004-000000000304"),
            Guid.Parse("c2000005-0005-4005-8005-000000000305"),
            Guid.Parse("c2000006-0006-4006-8006-000000000306"),
        ];

        public static readonly Guid[] ProductIds =
        [
            Guid.Parse("c3000001-0001-4001-8001-000000000401"),
            Guid.Parse("c3000002-0002-4002-8002-000000000402"),
            Guid.Parse("c3000003-0003-4003-8003-000000000403"),
            Guid.Parse("c3000004-0004-4004-8004-000000000404"),
            Guid.Parse("c3000005-0005-4005-8005-000000000405"),
            Guid.Parse("c3000006-0006-4006-8006-000000000406"),
            Guid.Parse("c3000007-0007-4007-8007-000000000407"),
            Guid.Parse("c3000008-0008-4008-8008-000000000408"),
            Guid.Parse("c3000009-0009-4009-8009-000000000409"),
            Guid.Parse("c300000a-0010-4010-8010-00000000040a"),
            Guid.Parse("c300000b-0011-4011-8011-00000000040b"),
            Guid.Parse("c300000c-0012-4012-8012-00000000040c"),
        ];

        public static readonly Guid[] ProviderIds =
        [
            Guid.Parse("c4000001-0001-4001-8001-000000000501"),
            Guid.Parse("c4000002-0002-4002-8002-000000000502"),
            Guid.Parse("c4000003-0003-4003-8003-000000000503"),
        ];

        public static readonly Guid[] CustomerIds =
        [
            Guid.Parse("c5000001-0001-4001-8001-000000000601"),
            Guid.Parse("c5000002-0002-4002-8002-000000000602"),
            Guid.Parse("c5000003-0003-4003-8003-000000000603"),
        ];

        public static readonly Guid[] PurchaseIds =
        [
            Guid.Parse("c6000001-0001-4001-8001-000000000701"),
            Guid.Parse("c6000002-0002-4002-8002-000000000702"),
        ];
    }
}

namespace ZadElealm.Core.Specifications
{
    public class CertificatesByUserSpecification : BaseSpecification<Core.Models.Certificate>
    {
        public CertificatesByUserSpecification(string userId) : base(x => x.UserId == userId)
        {
        }
    }
}

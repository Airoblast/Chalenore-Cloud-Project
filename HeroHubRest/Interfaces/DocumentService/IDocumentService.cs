namespace HeroHubRest.Interfaces.DocumentService
{
    public interface IDocumentService
    {
        Task<byte[]> GenerateApplicationPackAsync(IFormFile applicationDoc, IFormFile idDoc, IFormFile payslip, IFormFile bankStatement, List<IFormFile> contracts, List<IFormFile> otherDocs);

        Task<byte[]> GenerateApplicationPackFromStreamsAsync(Stream applicationDoc, Stream idDoc, Stream payslip, Stream bankStatement, List<Stream> contracts, List<Stream> otherDocs);

        Task<byte[]> GenerateOrderedPackAsync(List<Stream> orderedStreams, string vettingNotes = null);
    }
}

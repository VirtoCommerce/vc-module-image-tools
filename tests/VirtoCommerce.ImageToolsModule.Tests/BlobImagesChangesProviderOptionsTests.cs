using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VirtoCommerce.AssetsModule.Core.Assets;
using VirtoCommerce.ImageToolsModule.Core.Models;
using VirtoCommerce.ImageToolsModule.Core.Services;
using VirtoCommerce.ImageToolsModule.Data.ThumbnailGeneration;
using VirtoCommerce.Platform.Core.Caching;
using Xunit;

namespace VirtoCommerce.ImageToolsModule.Tests;

public class BlobImagesChangesProviderOptionsTests
{
    [Fact]
    public async Task GetOptionsCollection_ReadsAllPages()
    {
        var options = Enumerable.Range(0, 250).Select(x => new ThumbnailOption { Id = $"option-{x}" }).ToList();
        List<int> takes = [];
        var searchService = new Mock<IThumbnailOptionSearchService>();
        searchService
            .Setup(x => x.SearchAsync(It.IsAny<ThumbnailOptionSearchCriteria>(), It.IsAny<bool>()))
            .ReturnsAsync((ThumbnailOptionSearchCriteria criteria, bool _) =>
            {
                takes.Add(criteria.Take);
                return new ThumbnailOptionSearchResult { TotalCount = options.Count, Results = [.. options.Skip(criteria.Skip).Take(criteria.Take)] };
            });

        var provider = new TestProvider(searchService.Object);

        var result = await provider.GetOptions();

        Assert.Equal(options.Select(x => x.Id), result.Select(x => x.Id));
        Assert.True(takes.Count > 1);
        Assert.All(takes, x => Assert.NotEqual(int.MaxValue, x));
    }

    private sealed class TestProvider(IThumbnailOptionSearchService searchService)
        : BlobImagesChangesProvider(
            new Mock<IBlobStorageProvider>().Object,
            searchService,
            new Mock<IAllowedImageFormatsService>().Object,
            new Mock<IPlatformMemoryCache>().Object)
    {
        public Task<ICollection<ThumbnailOption>> GetOptions()
        {
            return GetOptionsCollection();
        }
    }
}

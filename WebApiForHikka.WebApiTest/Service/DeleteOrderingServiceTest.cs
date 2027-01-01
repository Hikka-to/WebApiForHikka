using FluentAssertions;
using Moq;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithoutSeoAddition.EpisodeImages;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Application.WithSeoAddition.Characters;
using WebApiForHikka.Application.WithSeoAddition.Episodes;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;

namespace WebApiForHikka.Test.Service;

public sealed class DeleteOrderingServiceTest
{
    [Fact]
    public async Task UserService_DeleteAsync_DoesNotDeleteFilesWhenRepositoryThrows()
    {
        var user = GetUserModels.GetSample();
        user.AvatarPath = "avatar.webp";
        user.BackdropPath = "backdrop.webp";

        var repoMock = new Mock<IUserRepository>();
        var fileHelperMock = new Mock<IFileHelper>();

        repoMock.Setup(r => r.GetAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        repoMock.Setup(r => r.DeleteAsync(user.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB delete failed"));

        var service = new UserService(repoMock.Object, fileHelperMock.Object);

        var act = () => service.DeleteAsync(user.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        fileHelperMock.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UserService_DeleteAsync_DeletesDbRecordBeforeFiles()
    {
        var user = GetUserModels.GetSample();
        user.AvatarPath = "avatar.webp";
        user.BackdropPath = "backdrop.webp";

        var callOrder = new List<string>();
        var repoMock = new Mock<IUserRepository>();
        var fileHelperMock = new Mock<IFileHelper>();

        repoMock.Setup(r => r.GetAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        repoMock.Setup(r => r.DeleteAsync(user.Id, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("db-delete"))
            .Returns(Task.CompletedTask);
        fileHelperMock.Setup(f => f.DeleteFile(It.IsAny<string>()))
            .Callback<string>(p => callOrder.Add($"file-delete:{p}"));

        var service = new UserService(repoMock.Object, fileHelperMock.Object);

        await service.DeleteAsync(user.Id, CancellationToken.None);

        callOrder.Should().Equal("db-delete", "file-delete:backdrop.webp", "file-delete:avatar.webp");
    }

    [Fact]
    public async Task AnimeService_DeleteAsync_DoesNotDeletePosterWhenRepositoryThrows()
    {
        var anime = GetAnimeModels.GetSample();
        anime.PosterPath = "poster.webp";

        var repoMock = new Mock<IAnimeRepository>();
        var backdropServiceMock = new Mock<IAnimeBackdropService>();
        var fileHelperMock = new Mock<IFileHelper>();

        backdropServiceMock.Setup(s => s.GetAllBackdropForAnimeAsync(anime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repoMock.Setup(r => r.GetAsync(anime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anime);
        repoMock.Setup(r => r.DeleteAsync(anime.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB delete failed"));

        var service = new AnimeService(repoMock.Object, backdropServiceMock.Object, fileHelperMock.Object);

        var act = () => service.DeleteAsync(anime.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        fileHelperMock.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AnimeService_DeleteAsync_MaterializesBackdropsAndDeletesDbBeforePosterFile()
    {
        var anime = GetAnimeModels.GetSample();
        anime.PosterPath = "poster.webp";
        var backdrop = GetAnimeBackdropModels.GetSample();
        backdrop.Path = "backdrop.webp";

        var callOrder = new List<string>();
        var repoMock = new Mock<IAnimeRepository>();
        var backdropServiceMock = new Mock<IAnimeBackdropService>();
        var fileHelperMock = new Mock<IFileHelper>();

        backdropServiceMock.Setup(s => s.GetAllBackdropForAnimeAsync(anime.Id, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("load-backdrops-async"))
            .ReturnsAsync([backdrop]);
        backdropServiceMock.Setup(s => s.DeleteAsync(backdrop.Id, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("delete-backdrop"))
            .Returns(Task.CompletedTask);
        repoMock.Setup(r => r.GetAsync(anime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anime);
        repoMock.Setup(r => r.DeleteAsync(anime.Id, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("db-delete"))
            .Returns(Task.CompletedTask);
        fileHelperMock.Setup(f => f.DeleteFile(It.IsAny<string>()))
            .Callback<string>(p => callOrder.Add($"file-delete:{p}"));

        var service = new AnimeService(repoMock.Object, backdropServiceMock.Object, fileHelperMock.Object);

        await service.DeleteAsync(anime.Id, CancellationToken.None);

        callOrder.Should().Equal("load-backdrops-async", "delete-backdrop", "db-delete", "file-delete:poster.webp");
    }

    [Fact]
    public async Task AnimeBackdropService_DeleteAsync_DoesNotDeleteFileWhenRepositoryThrows()
    {
        var backdrop = GetAnimeBackdropModels.GetSample();
        backdrop.Path = "backdrop.webp";

        var repoMock = new Mock<IAnimeBackdropRepository>();
        var fileHelperMock = new Mock<IFileHelper>();

        repoMock.Setup(r => r.GetAsync(backdrop.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(backdrop);
        repoMock.Setup(r => r.DeleteAsync(backdrop.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB delete failed"));

        var service = new AnimeBackdropService(repoMock.Object, fileHelperMock.Object);

        var act = () => service.DeleteAsync(backdrop.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        fileHelperMock.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CharacterService_DeleteAsync_DoesNotDeleteFileWhenRepositoryThrows()
    {
        var character = GetCharacterModels.GetSample();
        character.ImagePath = "character.webp";

        var repoMock = new Mock<ICharacterRepository>();
        var fileHelperMock = new Mock<IFileHelper>();

        repoMock.Setup(r => r.GetAsync(character.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(character);
        repoMock.Setup(r => r.DeleteAsync(character.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB delete failed"));

        var service = new CharacterService(repoMock.Object, fileHelperMock.Object);

        var act = () => service.DeleteAsync(character.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        fileHelperMock.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CharacterService_DeleteAsync_SkipsFileDeleteWhenPathIsWhitespace()
    {
        var character = GetCharacterModels.GetSample();
        character.ImagePath = "   ";

        var repoMock = new Mock<ICharacterRepository>();
        var fileHelperMock = new Mock<IFileHelper>();

        repoMock.Setup(r => r.GetAsync(character.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(character);
        repoMock.Setup(r => r.DeleteAsync(character.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = new CharacterService(repoMock.Object, fileHelperMock.Object);

        await service.DeleteAsync(character.Id, CancellationToken.None);

        fileHelperMock.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task EpisodeService_DeleteAsync_MaterializesImagesAsyncBeforeDeleting()
    {
        var episodeId = Guid.NewGuid();
        var episodeImage = GetEpisodeImageModels.GetSample();
        episodeImage.Path = "ep.webp";

        var callOrder = new List<string>();
        var repoMock = new Mock<IEpisodeRepository>();
        var episodeImageServiceMock = new Mock<IEpisodeImageService>();

        episodeImageServiceMock.Setup(s => s.GetEpisodeImagesForEpisodeAsync(episodeId, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("load-images-async"))
            .ReturnsAsync([episodeImage]);
        episodeImageServiceMock.Setup(s => s.DeleteAsync(episodeImage.Id, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("delete-image"))
            .Returns(Task.CompletedTask);
        repoMock.Setup(r => r.DeleteAsync(episodeId, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("db-delete"))
            .Returns(Task.CompletedTask);

        var service = new EpisodeService(repoMock.Object, episodeImageServiceMock.Object);

        await service.DeleteAsync(episodeId, CancellationToken.None);

        callOrder.Should().Equal("load-images-async", "delete-image", "db-delete");
    }
}

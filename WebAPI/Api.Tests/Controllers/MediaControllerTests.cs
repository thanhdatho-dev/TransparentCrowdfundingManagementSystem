using System.Text;
using API.Controllers;
using Application.DTOs.Blockchain;
using Application.Interfaces.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Api.Tests.Controllers
{
    public class MediaControllerTests
    {
        private readonly Mock<IMediaStorage> _storage = new();
        private readonly MediaController _sut;

        public MediaControllerTests() => _sut = new MediaController(_storage.Object);

        private static IFormFile FakeFile(string contentType, long length = 100, string name = "img.png")
        {
            var mock = new Mock<IFormFile>();
            mock.Setup(f => f.Length).Returns(length);
            mock.Setup(f => f.ContentType).Returns(contentType);
            mock.Setup(f => f.FileName).Returns(name);
            mock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(Encoding.UTF8.GetBytes("data")));
            return mock.Object;
        }

        [Fact]
        public async Task Upload_ValidImage_ReturnsOkWithUrl()
        {
            _storage.Setup(x => x.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MediaUploadResultDto { Url = "/uploads/x.png" });

            var result = await _sut.Upload(FakeFile("image/png"), CancellationToken.None);

            result.Should().BeOfType<OkObjectResult>()
                .Which.Value.Should().BeOfType<MediaUploadResultDto>()
                .Which.Url.Should().Be("/uploads/x.png");
        }

        [Fact]
        public async Task Upload_NullFile_ReturnsBadRequest()
        {
            var result = await _sut.Upload(null!, CancellationToken.None);

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Upload_EmptyFile_ReturnsBadRequest()
        {
            var result = await _sut.Upload(FakeFile("image/png", length: 0), CancellationToken.None);

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Upload_UnsupportedContentType_ReturnsBadRequest()
        {
            var result = await _sut.Upload(FakeFile("application/x-msdownload"), CancellationToken.None);

            result.Should().BeOfType<BadRequestObjectResult>();
            _storage.Verify(x => x.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}

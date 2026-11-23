using AutomaticTypeMapper;
using EndlessClient.GameExecution;
using EndlessClient.Rendering.Character;
using EOLib.Graphics;

namespace EndlessClient.Rendering.Factories
{
    [AutoMappedType]
    public class HealthBarRendererFactory : IHealthBarRendererFactory
    {
        private readonly IEndlessGameProvider _endlessGameProvider;
        private readonly INativeGraphicsManager _nativeGraphicsManager;
        private readonly ICharacterRendererProvider _characterRendererProvider;
        private readonly IClientWindowSizeProvider _clientWindowSizeProvider;

        public HealthBarRendererFactory(IEndlessGameProvider endlessGameProvider,
                                        INativeGraphicsManager nativeGraphicsManager,
                                        ICharacterRendererProvider characterRendererProvider,
                                        IClientWindowSizeProvider clientWindowSizeProvider)
        {
            _endlessGameProvider = endlessGameProvider;
            _nativeGraphicsManager = nativeGraphicsManager;
            _characterRendererProvider = characterRendererProvider;
            _clientWindowSizeProvider = clientWindowSizeProvider;
        }

        public IHealthBarRenderer CreateHealthBarRenderer(IMapActor parentReference)
        {
            return new HealthBarRenderer(
                _endlessGameProvider,
                _nativeGraphicsManager,
                _characterRendererProvider,
                _clientWindowSizeProvider,
                parentReference);
        }
    }

    public interface IHealthBarRendererFactory
    {
        IHealthBarRenderer CreateHealthBarRenderer(IMapActor entity);
    }
}

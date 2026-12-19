namespace DECK.Services
{
    public abstract class DisposableServiceBase : IDisposable
    {
        private bool _isDisposed = false;
        protected bool IsDisposed => _isDisposed;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }    

        protected virtual void Dispose(bool disposing)
        {
            if (_isDisposed) return;
            if (disposing) OnDisposeManaged();
            _isDisposed = true;
        }

        protected virtual void OnDisposeManaged()
        {
            
        }
    }
}
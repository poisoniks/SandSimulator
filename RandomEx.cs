namespace SandSimulator
{
    // Source - https://stackoverflow.com/a
    // Posted by Theodor Zoulias, modified by community. See post 'Timeline' for change history
    // Retrieved 2025-12-30, License - CC BY-SA 4.0

    public class RandomEx : Random
    {
        private uint _boolBits;

        public RandomEx() : base() { }
        public RandomEx(int seed) : base(seed) { }

        public bool NextBoolean()
        {
            _boolBits >>= 1;
            if (_boolBits <= 1) _boolBits = (uint)~this.Next();
            return (_boolBits & 1) == 0;
        }
    }

}

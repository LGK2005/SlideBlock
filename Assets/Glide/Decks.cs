namespace GlideLab
{
    public static class Decks
    {
        public static Piece[] Create(int map)
        {
            switch(map)
            {
                case 1: return new[]{
                    new Piece(1,2,0,"X","X"),
                    new Piece(6,4,1,"XX"),
                    new Piece(1,6,3,"X"),
                    new Piece(7,0,2,"XX",".X"),
                    new Piece(3,0,-1,"X","X","X"),
                    new Piece(3,4,-1,"X","X","X","X"),
                    new Piece(5,1,-1,"X","X","X","X","X"),
                    new Piece(5,7,-1,"X")};
                case 2: return new[]{
                    new Piece(1,2,0,"X.X","XXX"),
                    new Piece(2,2,3,"X"),
                    new Piece(5,1,2,".X.","XXX"),
                    new Piece(6,5,1,"XX","X."),
                    new Piece(4,4,4,"X","X","X"),
                    new Piece(0,6,5,"XXX"),
                    new Piece(4,0,-1,"X","X"),
                    new Piece(8,3,-1,"X","X"),
                    new Piece(2,5,-1,"X")};
                default: return new[]{
                    new Piece(1,3,0,"X.","X.","XX"),
                    new Piece(0,1,1,"XX"),
                    new Piece(6,4,2,"XXX",".X."),
                    new Piece(7,0,3,"XX","XX"),
                    new Piece(4,6,4,"XXX"),
                    new Piece(4,3,-1,"X","X","X")};
            }
        }
    }
}

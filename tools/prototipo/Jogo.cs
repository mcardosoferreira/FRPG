using System;
using System.Collections.Generic;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    public class Jogador
    {
        public int Id, Time;       // 0 a 9; time 0 ataca para a direita
        public int Vaga;           // 0 goleiro, 1 fixo, 2 e 3 alas, 4 pivô
        public Ficha Ficha;
        public Corredor Corpo;
        public double ParadoAte;   // perdeu a disputa
        public double SemTocarAte; // acabou de tocar na bola
        public Vetor Destino;
        public Motivo Motivo; public int Quem = -1; public double[] Notas; // explicam o Destino
        public int Lugar;          // qual dos nove lugares em volta da vaga ele escolheu, enquanto se desmarca
        public bool Freia;         // vem buscar a bola sem pressa
        public double Chega;       // quando deve alcançar a bola
        public Vetor CorrePara; public double CorreAte, DescansaAte; // corrida para uma área aberta
        public double ErroDoGoleiro;
        public bool SemDevolucao;  // goleiro que soltou a bola e nenhum adversário tocou nela ainda
        public bool Dispara;       // corre para a bola sem frear
        public bool Goleiro => Vaga == 0;
    }

    // Por que o jogador está indo para onde vai.
    public enum Motivo { ComBola, GoleiroSegura, NaBola, RecebePasse, Pressiona, Cerca, Cobertura, Marca, VoltaVaga, RecuaNaReposicao, Desmarca, FechaAngulo, SaiNosPes, DefendeChute, Domina, Recompoe, Corre }

    public struct Razao
    {
        public Motivo Motivo;
        public int Quem;          // o adversário marcado; -1 quando não há
        public Vetor Destino, Vaga; // Vaga: o lugar tático dele naquele instante
        public double Parado;     // segundos que ainda fica parado por ter perdido a disputa
        public double[] Notas;    // Desmarca: a nota dos nove lugares examinados em volta da vaga
    }

    public enum Lance { Saida, Passe, PasseErrado, Desarme, Drible, Chute, Defesa, Bloqueio, Gol, ParaFora, Recuperacao, Chutao, GolContra }

    public struct Evento
    {
        public double Tempo;
        public Lance Lance;
        public int Jogador, Outro; // Outro = -1 quando não há
        public int Decisao;        // índice em Decisoes; -1 quando não há
        public double Cos;         // na disputa, de onde vem o marcador: 1 = de frente, 0 = de lado, -1 = por trás
    }

    public class Foto { public double Tempo; public Vetor Bola; public Vetor[] Jogadores; public int Dono; public bool Corte; public Razao[] Razoes; }

    public class NumerosDoTime
    {
        public int Gols, Chutes, Chutoes, NoAlvo, Defesas, Passes, Certos, Enfiados, EnfiadosCertos, Corridas, Disputas, Dribles, Decisoes;
        public double Posse, Perda; // Perda = soma de (melhor nota − nota da escolhida)
    }

    public class Partida
    {
        public NumerosDoTime[] Times = { new NumerosDoTime(), new NumerosDoTime() };
        public List<Evento> Eventos = new List<Evento>();
        public List<Decisao> Decisoes = new List<Decisao>();
        public List<Foto> Fotos;
        public double MaiorEspera; // maior tempo seguido sem ninguém com a bola
        // Chance prevista e o que aconteceu, para saber se as notas fazem sentido.
        public List<(double prevista, bool certo)> PassesPrevistos = new List<(double, bool)>();
        public List<(double prevista, bool certo)> ChutesPrevistos = new List<(double, bool)>();
    }

    // Um jogo curto de 5×5. A cada passo: decide quem tem a bola, todos correm, e o contato resolve o resto.
    public class SimuladorDeJogo
    {
        enum Rola { Passe, Chute, Solta, Reposicao }

        // Onde cada vaga fica, em fração do campo, para o time que ataca para a direita.
        static readonly Vetor[] Base = { new Vetor(0.03, 0.5), new Vetor(0.28, 0.5), new Vetor(0.47, 0.18), new Vetor(0.47, 0.82), new Vetor(0.68, 0.5) };

        readonly AjustesJogo _a;
        readonly IRandom _rng;
        readonly Jogador[] _j = new Jogador[10];
        readonly Avaliador _av;
        readonly Partida _p = new Partida();
        readonly bool _gravar;

        double _t;
        // Com dono, a bola está no pé dele. Sem dono, segue _bola.
        Jogador _dono;
        double _protegidaAte, _proximaDecisao, _donoDesde, _dominaAte;
        double _torto;           // metros que o passe em andamento desvia por metro andado
        Vetor _conduzPara;
        Bola _bola;
        Rola _rola;
        double _inicioDaBola;
        Jogador _tocou;          // último a tocar
        bool _enfiado;
        bool _dominando; // recebeu e ainda não pôde decidir
        int _alvoDoPasse = -1, _timeDaReposicao = -1, _decisaoDoToque = -1;
        double _previsto = -1;   // chance prevista do passe ou chute em andamento
        double _semDonoDesde;
        double _forca;           // com que a bola saiu do último toque
        bool _afastando;         // o chute em andamento é um chutão: não conta como finalização
        bool _corte;

        SimuladorDeJogo(Ficha[] fichas, AjustesJogo a, IRandom rng, bool gravar)
        {
            _a = a; _rng = rng; _gravar = gravar;
            for (int i = 0; i < 10; i++)
                _j[i] = new Jogador { Id = i, Time = i / 5, Vaga = i % 5, Ficha = fichas[i], Corpo = new Corredor(new Vetor(0, 0), fichas[i].Fisico, a) };
            _av = new Avaliador(a, _j, gravar);
            if (gravar) _p.Fotos = new List<Foto>();
        }

        // fichas: 5 do time 0 e 5 do time 1, na ordem das vagas.
        public static Partida Jogar(Ficha[] fichas, AjustesJogo a, IRandom rng, bool gravar = false)
            => new SimuladorDeJogo(fichas, a, rng, gravar).Rodar();

        Partida Rodar()
        {
            DarSaida(_rng.Next(0, 2));
            int passos = (int)Math.Round(_a.Duracao / _a.Passo), pensa = Math.Max(1, (int)Math.Round(_a.Pensar / _a.Passo));
            for (int i = 0; i < passos; i++)
            {
                _t = i * _a.Passo;
                if (i % pensa == 0)
                {
                    if (_dono != null && _t + 1e-9 >= _proximaDecisao) Decidir();
                    Posicionar();
                    if (_gravar) Fotografar();
                }
                Mover();
            }
            _t = passos * _a.Passo;
            if (_gravar) Fotografar();
            return _p;
        }

        // ---------- Decisão e toque ----------

        void Decidir()
        {
            _dominando = false;
            var d = _av.Decidir(_dono, _t, _rng);
            var o = d.Opcoes[d.Escolhida];
            if (_dono.Goleiro && o.Chance < _a.PasseBomDoGoleiro && _t - _donoDesde < _a.GoleiroEspera)
            {
                _proximaDecisao = _t + _a.EntreDecisoes; // ninguém livre: espera o time se mexer
                return;
            }
            int indice = _p.Decisoes.Count;
            _p.Decisoes.Add(d);
            double melhor = double.MinValue;
            foreach (var x in d.Opcoes) melhor = Math.Max(melhor, x.Nota);
            var n = _p.Times[_dono.Time];
            n.Decisoes++; n.Perda += melhor - o.Nota;

            if (o.Acao == Acao.Conduzir)
            {
                _conduzPara = o.Ponto;
                _proximaDecisao = _t + _a.EntreDecisoes;
                return;
            }
            var j = _dono;
            var de = j.Corpo.Posicao;
            var reto = o.Ponto - de;
            double lado = SimuladorDePasse.Normal(_rng), forca;
            if (o.Acao == Acao.Passar)
            {
                lado *= _a.Desvio(j.Ficha.Passe);
                forca = Bola.ForcaPara(reto.Tamanho, o.Enfiado ? _a.ChegadaNoEspaco : _a.VelocidadeNaChegada, _a.FreioDaBola)
                        * Math.Max(0.1, 1 + SimuladorDePasse.Normal(_rng) * _a.ErroDeForca(j.Ficha.Passe));
                n.Passes++; if (o.Enfiado) n.Enfiados++;
                _enfiado = o.Enfiado;
                _torto = Math.Abs(lado); d.Torto = lado;
                if (j.Goleiro) j.SemDevolucao = true;
                Soltar(Rola.Passe, de, reto.Direcao + reto.Direcao.Lado * lado, forca);
                _alvoDoPasse = o.Para;
            }
            else if (o.Acao == Acao.Chutar)
            {
                lado *= _a.Chute(j.Ficha.Finalizacao);
                n.Chutes++;
                Anotar(Lance.Chute, j, null, indice);
                Soltar(Rola.Chute, de, reto.Direcao + reto.Direcao.Lado * lado, _a.ForcaDoChute);
            }
            else
            {
                lado *= _a.DesvioDoChutao(j.Ficha.Passe);
                forca = _a.ForcaDoChutao * Math.Max(0.3, 1 + SimuladorDePasse.Normal(_rng) * _a.ErroDoChutao(j.Ficha.Passe));
                n.Chutoes++; d.Torto = lado;
                Anotar(Lance.Chutao, j, null, indice);
                Soltar(Rola.Chute, de, reto.Direcao + reto.Direcao.Lado * lado, forca);
            }
            _decisaoDoToque = indice;
            _previsto = o.Chance;
            _afastando = o.Acao == Acao.Afastar;
        }

        void Soltar(Rola tipo, Vetor de, Vetor direcao, double forca, double quando = -1)
        {
            if (quando < 0) quando = _t;
            _tocou = _dono ?? _tocou;
            _tocou.SemTocarAte = quando + 0.5;
            _dono = null; _rola = tipo; _alvoDoPasse = -1; _timeDaReposicao = -1; _decisaoDoToque = -1; _previsto = -1;
            _bola = new Bola(de, direcao.Direcao, forca, _a.FreioDaBola); _forca = forca;
            _inicioDaBola = _semDonoDesde = quando;
        }

        void Dominar(Jogador j, double quando)
        {
            _p.MaiorEspera = Math.Max(_p.MaiorEspera, quando - _semDonoDesde);
            _donoDesde = quando;
            Tocou(j);
            _dominaAte = 0;
            _dono = j; _tocou = j; _conduzPara = j.Corpo.Posicao; _dominando = false;
            _protegidaAte = quando + (j.Goleiro ? 99 : _timeDaReposicao >= 0 ? 1 : _a.BolaProtegida);
            _proximaDecisao = quando + (j.Goleiro ? _a.GoleiroSegura : _a.Dominio);
            _rola = Rola.Solta; _timeDaReposicao = -1; _alvoDoPasse = -1;
        }

        // O toque de um time libera o goleiro do outro.
        void Tocou(Jogador j) => _j[(1 - j.Time) * 5].SemDevolucao = false;

        // ---------- Sem a bola ----------

        Vetor BolaAgora => _dono != null ? _dono.Corpo.Posicao : _bola.Em(_t - _inicioDaBola);

        // Lugar tático: a vaga, empurrada na direção da bola.
        Vetor Vaga(Jogador j, Vetor bola)
        {
            var b = Base[j.Vaga];
            double x = b.X * _a.CampoX, y = b.Y * _a.CampoY;
            if (j.Time == 1) { x = _a.CampoX - x; y = _a.CampoY - y; }
            // Bola na mão do goleiro adversário: recua e espera.
            if (_dono != null && _dono.Goleiro && _dono.Time != j.Time) x -= Avaliador.Frente(j.Time) * _a.RecuoNaReposicao;
            double anda = (bola.X - _a.CampoX / 2) * Avaliador.Frente(j.Time);
            bool nossa = (_dono ?? _tocou)?.Time == j.Time;
            anda *= nossa && anda < 0 ? _a.SaindoDaDefesa : _a.AndaComABola;
            return Dentro(new Vetor(x + anda * Avaliador.Frente(j.Time), y + (bola.Y - _a.CampoY / 2) * 0.3));
        }

        Vetor Dentro(Vetor p) => new Vetor(Math.Max(1, Math.Min(_a.CampoX - 1, p.X)), Math.Max(1, Math.Min(_a.CampoY - 1, p.Y)));

        void Posicionar()
        {
            var bola = BolaAgora;
            int posse = _dono != null ? _dono.Time : _rola == Rola.Reposicao ? _timeDaReposicao : _tocou.Time;
            bool livre = _dono == null && _rola != Rola.Chute;

            for (int time = 0; time < 2; time++)
            {
                Jogador perto = null; // quem vai na bola
                double menor = double.MaxValue;
                foreach (var j in _j)
                {
                    if (j.Time != time || j == _dono) continue;
                    j.Dispara = false; j.Quem = -1;
                    if (j.Goleiro) { Goleiro(j, bola); if (!livre) continue; }
                    if (livre)
                    {
                        if (_rola == Rola.Reposicao && time != _timeDaReposicao) continue;
                        var ponto = Alcancar(j, out double quando);
                        if (j.Goleiro && (ponto - _av.GolDe(time)).Tamanho > _a.AreaDoGoleiro) continue;
                        j.Chega = _t + quando;
                        // Quem é o alvo do passe tem preferência no próprio time.
                        if (j.Id == _alvoDoPasse) quando -= 0.5;
                        if (quando < menor) { menor = quando; perto = j; j.Destino = ponto; }
                    }
                    else if (_dono != null && time != _dono.Time && !_dono.Goleiro)
                    {
                        double quando = j.Corpo.TempoAte(bola, 0) + Math.Max(0, j.ParadoAte - _t);
                        if (quando < menor) { menor = quando; perto = j; }
                    }
                }
                if (perto != null) { perto.Dispara = livre && _rola != Rola.Reposicao; perto.Freia = SemPressa(perto);
                    // Para onde a bola já está ao alcance, em vez de passar por cima dela.
                    if (perto.Freia) { var ate = perto.Destino - perto.Corpo.Posicao; perto.Destino = perto.Corpo.Posicao + ate.Direcao * Math.Max(0, ate.Tamanho - 0.8 * _a.Alcance); } }
                if (perto != null && livre) perto.Motivo = perto.Id == _alvoDoPasse ? Motivo.RecebePasse : Motivo.NaBola;
                if (perto != null && !livre) // cerca pelo lado do próprio gol
                {
                    var ateOGol = _av.GolDe(time) - bola;
                    double folga = ateOGol.Tamanho > _a.LinhaDePressao ? _a.DistanciaDoCerco : 0.5;
                    perto.Motivo = folga > 0.5 ? Motivo.Cerca : Motivo.Pressiona;
                    perto.Quem = _dono.Id;
                    perto.Destino = bola + _dono.Corpo.Velocidade * 0.25 + ateOGol.Direcao * folga;
                }

                foreach (var j in _j)
                {
                    if (j.Time != time || j == _dono || j == perto) continue;
                    if (j.Goleiro) { Goleiro(j, bola); continue; }
                    j.Dispara = false;
                    if (time != posse) { j.CorreAte = 0; j.Destino = Marcar(j, bola, perto); }
                    else j.Destino = Correr(j) ? j.CorrePara : Desmarcar(j, bola);
                }
            }
            if (_dono != null) { _dono.Destino = _conduzPara; _dono.Motivo = _dono.Goleiro ? Motivo.GoleiroSegura : _dominando ? Motivo.Domina : Motivo.ComBola; _dono.Quem = -1; }
        }

        // Vem para trás buscar o passe, e nenhum adversário chega ao ponto perto da hora da bola.
        bool SemPressa(Jogador j)
        {
            if (!_a.FreiaAoReceber || j.Id != _alvoDoPasse || !j.Dispara || (j.Destino - j.Corpo.Posicao).X * Avaliador.Frente(j.Time) >= 0) return false;
            foreach (var m in _j) if (m.Time != j.Time && m.Corpo.TempoAte(j.Destino, _a.Alcance) < j.Chega - _t + _a.Folgado) return false;
            return true;
        }

        // O primeiro ponto do caminho da bola a que ele chega a tempo; senão, onde ela para.
        Vetor Alcancar(Jogador j, out double quando)
        {
            double jaRolou = _t - _inicioDaBola, primeiro = -1, valor = double.MinValue;
            Vetor melhor = new Vetor(0, 0); quando = 0;
            bool escolhe = _a.DeixaCorrer > 0 && _rola == Rola.Passe && j.Id == _alvoDoPasse && !j.Goleiro;
            double espera = Math.Max(0, Math.Max(_rola == Rola.Passe ? _inicioDaBola + _a.Reacao : 0, Math.Max(j.ParadoAte, j.SemTocarAte)) - _t);
            for (double t = 0; jaRolou + t < _bola.Parada; t += 0.1)
            {
                var p = _bola.Em(jaRolou + t);
                if (p.X < 0 || p.Y < 0 || p.X > _a.CampoX || p.Y > _a.CampoY) break;
                if (j.Corpo.Consegue(p, t - espera, _a.Alcance, _a.FreioNaBola) && espera + j.Corpo.TempoAte(p, _a.Alcance) <= t)
                {
                    if (!escolhe) { quando = t; return p; }
                    if (primeiro < 0) primeiro = t;
                    if (t > primeiro + _a.DeixaCorrer) break;
                    // Só espera mais à frente se nenhum adversário chega perto da bola antes.
                    if (t > primeiro)
                    {
                        bool seguro = true;
                        foreach (var m in _j) if (m.Time != j.Time && m.Corpo.TempoAte(p, _a.Alcance) < t + 0.4) seguro = false;
                        if (!seguro) break;
                    }
                    double v = _av.ValorDoLugar(p, j.Time);
                    if (v > valor + 1e-6) { valor = v; melhor = p; quando = t; }
                }
            }
            if (primeiro >= 0) return melhor;
            var fim = Dentro(_bola.Em(_bola.Parada));
            quando = Math.Max(_bola.Parada - jaRolou, espera + j.Corpo.TempoAte(fim, _a.Alcance));
            return fim;
        }

        // Dispara para uma área aberta à frente ou ao lado, a que ele chega antes de qualquer adversário.
        // Corre mesmo sem garantia de passe: quem tem a bola decide se vale a pena lançar.
        bool Correr(Jogador j)
        {
            if (j.CorreAte > 0)
            {
                if (_t < j.CorreAte && (j.CorrePara - j.Corpo.Posicao).Tamanho > 1.5) { j.Motivo = Motivo.Corre; j.Dispara = true; return true; }
                j.CorreAte = 0; j.DescansaAte = _t + _a.CorridaPausa;
            }
            if (_dono == null || j.Vaga == 1 || _t < j.DescansaAte) return false;
            int correndo = 0;
            foreach (var c in _j) if (c.Time == j.Time && c.CorreAte > _t) correndo++;
            if (correndo >= _a.Corridas) return false;
            double melhor = 0, aqui = _av.ValorDoLugar(j.Corpo.Posicao, j.Time);
            foreach (var p in _av.Espacos(j))
            {
                double folga = _av.Folga(j, p, 0), ganho = _av.ValorDoLugar(p, j.Time) - aqui;
                if (folga < _a.CorridaFolga || ganho < -0.005) continue;
                bool ocupado = false;
                foreach (var c in _j) if (c.Time == j.Time && c != j && (c.Destino - p).Tamanho < 5) ocupado = true;
                double nota = ganho + 0.05 * Math.Min(1, folga);
                if (!ocupado && nota > melhor) { melhor = nota; j.CorrePara = p; }
            }
            if (melhor <= 0) return false;
            j.CorreAte = _t + _a.CorridaDura; j.Motivo = Motivo.Corre; j.Dispara = true;
            _p.Times[j.Time].Corridas++;
            return true;
        }

        // Procura, em volta da vaga, um lugar longe de adversários, com caminho livre até a bola e que valha mais.
        Vetor Desmarcar(Jogador j, Vetor bola)
        {
            var vaga = Vaga(j, bola);
            Vetor melhor = vaga; double nota = double.MinValue;
            int atual = j.Motivo == Motivo.Desmarca ? j.Lugar : -1; // já vinha se desmarcando: prefere ficar no mesmo lugar
            j.Motivo = Motivo.Desmarca;
            j.Notas = _gravar ? new double[9] : null;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var p = Dentro(vaga + new Vetor(dx * 4, dy * 4));
                    double espaco = 6, corredor = 3;
                    var linha = p - bola;
                    foreach (var m in _j)
                    {
                        if (m.Time == j.Time) { if (m != j && (m.Destino - p).Tamanho < 5) espaco -= 2; continue; }
                        espaco = Math.Min(espaco, (m.Corpo.Posicao - p).Tamanho);
                        var ate = m.Corpo.Posicao - bola;
                        double ao = ate.Escalar(linha.Direcao);
                        if (ao > 0 && ao < linha.Tamanho) corredor = Math.Min(corredor, Math.Abs(ate.Escalar(linha.Direcao.Lado)));
                    }
                    double n = espaco / 6 + corredor / 3 + 3 * _av.ValorDoLugar(p, j.Time) - 0.03 * (p - j.Corpo.Posicao).Tamanho;
                    int lugar = (dx + 1) * 3 + dy + 1;
                    if (_gravar) j.Notas[lugar] = n;
                    if (lugar == atual) n += _a.Firmeza;
                    if (n > nota) { nota = n; melhor = p; j.Lugar = lugar; }
                }
            return melhor;
        }

        bool Ultimo(Jogador j, Jogador naBola, Vetor gol)
        {
            double meu = (j.Corpo.Posicao - gol).Tamanho;
            foreach (var c in _j)
                if (c.Time == j.Time && c != j && c != naBola && !c.Goleiro && _t >= c.ParadoAte && (c.Corpo.Posicao - gol).Tamanho < meu) return false;
            return _t >= j.ParadoAte;
        }

        // Fica entre o adversário mais próximo da própria vaga e o gol, sem abandonar a vaga.
        Vetor Marcar(Jogador j, Vetor bola, Jogador naBola)
        {
            var lugar = LugarNaMarcacao(j, bola, naBola);
            var gol = _av.GolDe(j.Time);
            double daBola = (bola - gol).Tamanho, limite = Math.Max(3, daBola - _a.FicaAtras);
            if (daBola > _a.Recompoe || (_dono != null && _dono.Goleiro) || (lugar - gol).Tamanho <= limite) return lugar;
            j.Motivo = Motivo.Recompoe; j.Quem = -1;
            return Dentro(gol + (lugar - gol).Direcao * limite);
        }

        Vetor LugarNaMarcacao(Jogador j, Vetor bola, Jogador naBola)
        {
            var vaga = Vaga(j, bola);
            j.Motivo = Motivo.RecuaNaReposicao;
            if (_dono != null && _dono.Goleiro) return vaga;
            var gol = _av.GolDe(j.Time);
            // Perto do gol, quem está mais recuado larga o seu homem e fecha o caminho entre a bola e o gol.
            j.Motivo = Motivo.Cobertura;
            if (_dono != null && (bola - gol).Tamanho < _a.AreaDaCobertura && Ultimo(j, naBola, gol))
                return bola + (gol - bola).Direcao * Math.Min(_a.Cobertura, (gol - bola).Tamanho / 2);
            Jogador alvo = null; double menor = 12;
            foreach (var m in _j)
            {
                if (m.Time == j.Time || m.Goleiro || m == _dono) continue;
                double d = (m.Corpo.Posicao - vaga).Tamanho;
                foreach (var c in _j) // já tem outro marcador mais perto
                    if (c.Time == j.Time && c != j && c != naBola && !c.Goleiro && c.Id < j.Id && (c.Destino - m.Corpo.Posicao).Tamanho < 3) d += 6;
                if (d < menor) { menor = d; alvo = m; }
            }
            j.Motivo = Motivo.VoltaVaga;
            if (alvo == null) return vaga;
            j.Motivo = Motivo.Marca; j.Quem = alvo.Id;
            var onde = Dentro(alvo.Corpo.Posicao + alvo.Corpo.Velocidade * _a.Antecipa);
            var ateOGol = gol - onde;
            double folga = _a.MarcaA + _a.Afrouxa * Math.Max(0, ateOGol.Tamanho - _a.ColaAte);
            var lugar = onde + ateOGol.Direcao * folga + (bola - onde).Direcao * 0.7;
            return Dentro(lugar * 0.7 + vaga * 0.3);
        }

        // Na linha entre a bola e o meio do gol, com o erro do Posicionamento, refeito a cada segundo.
        void Goleiro(Jogador j, Vetor bola)
        {
            if ((int)Math.Round(_t / _a.Passo) % Math.Max(1, (int)Math.Round(1 / _a.Passo)) == 0)
                j.ErroDoGoleiro = SimuladorDePasse.Normal(_rng) * _a.GoleiroMal(j.Ficha.Posicionamento);
            var gol = _av.GolDe(j.Time);
            if (_dono == null && _rola == Rola.Chute && _tocou.Time != j.Time) // vai ao encontro do chute
            {
                j.Motivo = Motivo.DefendeChute;
                var dir = (_bola.Em(_bola.Parada) - bola).Direcao;
                j.Destino = bola + dir * Math.Max(0, (j.Corpo.Posicao - bola).Escalar(dir));
                return;
            }
            if (_dono != null && _dono.Time != j.Time && (bola - gol).Tamanho < _a.SaiNosPes)
            {
                j.Motivo = Motivo.SaiNosPes; j.Quem = _dono.Id;
                j.Destino = bola;
                return;
            }
            j.Motivo = Motivo.FechaAngulo;
            var p = gol + (bola - gol).Direcao * Math.Min(_a.GoleiroAdiantado, (bola - gol).Tamanho * 0.4);
            j.Destino = new Vetor(Math.Max(0.5, Math.Min(_a.CampoX - 0.5, p.X)), p.Y + j.ErroDoGoleiro);
        }

        // ---------- Movimento e contato ----------

        void Mover()
        {
            var antes = new Vetor[10];
            for (int i = 0; i < 10; i++)
            {
                var j = _j[i];
                antes[i] = j.Corpo.Posicao;
                // Quem perdeu a disputa volta a correr no instante certo, mesmo no meio do passo.
                double preso = Math.Max(0, Math.Min(_a.Passo, j.ParadoAte - _t)), resto = _a.Passo - preso;
                if (preso > 1e-9) j.Corpo.Andar(j.Corpo.Posicao, preso);
                bool reagindo = _dono == null && (_rola == Rola.Passe || _rola == Rola.Chute) && _t < _inicioDaBola + _a.Reacao - 1e-9;
                if (resto <= 1e-9) { }
                else if (j == _dono && j.Goleiro) j.Corpo.Andar(j.Corpo.Posicao, resto);
                else if (!reagindo) j.Corpo.Andar(j.Destino, resto, j == _dono ? _av.Ritmo(j, j.Destino) : Ritmo(j), (!j.Dispara || j.Freia && _dono == null && j.Id == _alvoDoPasse) && j != _dono, j == _dono && _dominando ? _a.FreioNoDominio : NaBola(j) ? _a.FreioNaBola : 0);
                else j.Corpo.Andar(j.Corpo.Posicao + j.Corpo.Velocidade, resto, Math.Min(1, j.Corpo.Velocidade.Tamanho / j.Corpo.Maxima));
                j.Corpo.Posicao = new Vetor(Math.Max(0, Math.Min(_a.CampoX, j.Corpo.Posicao.X)), Math.Max(0, Math.Min(_a.CampoY, j.Corpo.Posicao.Y)));
            }
            if (_dono != null) { _p.Times[_dono.Time].Posse += _a.Passo; Disputar(antes); }
            else if (_rola == Rola.Chute) RolarChute(antes);
            else RolarBola(antes);
        }

        bool NaBola(Jogador j) => _dono == null && j.Dispara && (j.Motivo == Motivo.NaBola || j.Motivo == Motivo.RecebePasse);

        // Quem vai na bola controla o passo para chegar junto com a bola, em vez de passar do ponto.
        double Ritmo(Jogador j) => !NaBola(j) || (!_a.ChegaComABola && j.Id != _alvoDoPasse) ? 1
            : Math.Min(1, _a.PressaNaBola * (j.Destino - j.Corpo.Posicao).Tamanho / (Math.Max(0.05, j.Chega - _t) * j.Corpo.Maxima));

        // Marcador que encosta em quem tem a bola disputa. Quem perde fica parado um instante.
        void Disputar(Vetor[] antes)
        {
            var d = _dono;
            bool apertado = false;
            Jogador m = null; double parte = double.PositiveInfinity; // o primeiro que encosta
            for (int k = 0; k < 10; k++)
            {
                var x = _j[(k + (int)Math.Round(_t / _a.Passo)) % 10]; // no empate, muda quem é visto primeiro, para não favorecer um time
                if (x.Time == d.Time) continue;
                if ((x.Corpo.Posicao - d.Corpo.Posicao).Tamanho < _a.Pressao) apertado = true;
                double s = ContatoDesde(Math.Max(_protegidaAte, x.ParadoAte), antes[x.Id] - antes[d.Id], x.Corpo.Posicao - d.Corpo.Posicao, _a.AlcanceDoDesarme);
                if (s <= 1 && s < parte) { parte = s; m = x; }
            }
            if (m != null)
            {
                double quando = _t + parte * _a.Passo;
                _p.Times[d.Time].Disputas++;
                // Parado, vale como se corresse para o gol.
                var rumo = d.Corpo.Velocidade.Tamanho > 1 ? d.Corpo.Velocidade.Direcao : new Vetor(Avaliador.Frente(d.Time), 0);
                double cos = rumo.Escalar((m.Corpo.Posicao - d.Corpo.Posicao).Direcao);
                if (_rng.NextDouble() < _av.ChanceDeDesarme(m, d, cos))
                {
                    Anotar(Lance.Desarme, m, d, _p.Decisoes.Count - 1, quando, cos);
                    Parar(d, antes[d.Id], parte, quando);
                    _semDonoDesde = quando;
                    Dominar(m, quando);
                    return;
                }
                _p.Times[d.Time].Dribles++;
                Anotar(Lance.Drible, d, m, _p.Decisoes.Count - 1, quando, cos);
                Parar(m, antes[m.Id], parte, quando);
                _protegidaAte = quando + _a.BolaProtegida;
            }
            if (apertado) _proximaDecisao = Math.Min(_proximaDecisao, Math.Max(_dominaAte, _t + _a.Passo));
        }

        // Quem perde a disputa volta ao ponto do contato e freia no que sobrou do passo.
        void Parar(Jogador j, Vetor antes, double parte, double quando)
        {
            j.ParadoAte = quando + _a.PerdeuADisputa;
            j.Corpo.Posicao = antes + (j.Corpo.Posicao - antes) * parte;
            if (parte < 1) j.Corpo.Andar(j.Corpo.Posicao, (1 - parte) * _a.Passo);
        }

        // Em que parte do passo (0 a 1) os dois se encostam, contando só a partir do instante "livre".
        double ContatoDesde(double livre, Vetor antes, Vetor depois, double alcance)
        {
            double f = Math.Max(0, (livre - _t) / _a.Passo);
            if (f >= 1) return double.PositiveInfinity;
            return f + (1 - f) * SimuladorDePasse.Contato(antes + (depois - antes) * f, depois, alcance);
        }

        void RolarBola(Vetor[] antes)
        {
            Vetor b0 = _bola.Em(_t - _inicioDaBola), b1 = _bola.Em(_t + _a.Passo - _inicioDaBola);
            double primeiro = SimuladorDePasse.Saida(b0, b1, _a);
            Jogador quem = null;
            for (int k = 0; k < 10; k++)
            {
                var j = _j[(k + (int)Math.Round(_t / _a.Passo)) % 10];
                if (_rola == Rola.Reposicao && j.Time != _timeDaReposicao) continue;
                double s = ContatoDesde(Math.Max(j.SemTocarAte, j.ParadoAte), antes[j.Id] - b0, j.Corpo.Posicao - b1, _a.Alcance);
                if (s < primeiro) { primeiro = s; quem = j; }
            }
            if (primeiro > 1) return;
            double quando = _t + primeiro * _a.Passo;
            if (quem == null) { Saiu(b0 + (b1 - b0) * primeiro, quando); return; }
            if (_rola == Rola.Passe)
            {
                bool certo = quem.Time == _tocou.Time;
                if (certo) { _p.Times[_tocou.Time].Certos++; if (_enfiado) _p.Times[_tocou.Time].EnfiadosCertos++; }
                _p.PassesPrevistos.Add((_previsto, certo));
                Anotar(certo ? Lance.Passe : Lance.PasseErrado, _tocou, quem, _decisaoDoToque, quando);
            }
            else if (_rola == Rola.Solta) Anotar(Lance.Recuperacao, quem, null, -1, quando);
            bool passe = _rola == Rola.Passe && quem.Time == _tocou.Time && !quem.Goleiro;
            double desvio = passe ? _torto * (_bola.Em(quando - _inicioDaBola) - _bola.Em(0)).Tamanho : 0;
            bool reposicao = _rola == Rola.Reposicao;
            Dominar(quem, quando);
            // Passe torto demora mais para ser dominado, e o marcador tem tempo de chegar.
            if (passe) _dominaAte = _proximaDecisao = _proximaDecisao + Math.Min(_a.DominioMaximo, desvio * _a.DominioTorto);
            if (_a.DominaAndando && !quem.Goleiro && !reposicao) { _conduzPara = _av.Espaco(quem, quando, _proximaDecisao - quando); _dominando = true; }
        }

        // Sem o goleiro, a bola entraria? Só esses chutes contam como "no alvo".
        bool IaNoGol(Vetor a, Vetor b, int time)
        {
            var gol = _av.GolContra(time);
            double anda = (b.X - a.X) * Avaliador.Frente(time);
            if (anda <= 0) return false;
            double y = a.Y + (b.Y - a.Y) * ((gol.X - a.X) * Avaliador.Frente(time) / anda);
            return Math.Abs(y - gol.Y) <= _a.LarguraDoGol / 2;
        }

        // O chute é rápido demais para um passo só: o passo é dividido em dez.
        void RolarChute(Vetor[] antes)
        {
            const int partes = 10;
            var anterior = _bola.Em(_t - _inicioDaBola);
            for (int i = 1; i <= partes; i++)
            {
                double f = (double)i / partes, quando = _t + f * _a.Passo, depois = quando - _inicioDaBola;
                var b = _bola.Em(depois);
                double s = SimuladorDePasse.Saida(anterior, b, _a);
                foreach (var j in _j)
                {
                    if (j.Time == _tocou.Time || quando < j.ParadoAte) continue;
                    var p = antes[j.Id] + (j.Corpo.Posicao - antes[j.Id]) * f;
                    double alcance = j.Goleiro ? _av.AlcanceDoGoleiro(j, depois) : _a.AlcanceDoBloqueio;
                    // Só na passagem mais próxima: o goleiro não "puxa" a bola que ainda vai chegar.
                    double c = SimuladorDePasse.Contato(p - anterior, p - b, alcance);
                    bool passando = (b - p).Escalar(b - anterior) >= 0 || (b - p).Tamanho < 0.5;
                    if (c > 1 || c > s || (j.Goleiro && !passando)) continue;
                    var ponto = anterior + (b - anterior) * c;
                    bool goleiro = j.Goleiro;
                    var chutou = _tocou;
                    if (!_afastando)
                    {
                        _p.ChutesPrevistos.Add((_previsto, false));
                        if (goleiro && IaNoGol(anterior, b, chutou.Time)) { _p.Times[chutou.Time].NoAlvo++; _p.Times[j.Time].Defesas++; }
                    }
                    Anotar(_afastando ? Lance.Recuperacao : goleiro ? Lance.Defesa : Lance.Bloqueio, j, chutou, _decisaoDoToque, quando);
                    if (goleiro && (ponto - p).Tamanho <= 1.2) { Dominar(j, quando); return; }
                    // Rebote: o goleiro espalma para o lado; no bloqueio, a bola volta para qualquer direção.
                    _tocou = j;
                    Tocou(j);
                    double desvio = _rng.NextDouble() * 3 - 1.5;
                    if (goleiro) desvio = (ponto.Y >= p.Y ? 1 : -1) * (1.5 + Math.Abs(desvio));
                    var volta = new Vetor(Avaliador.Frente(j.Time), desvio);
                    Soltar(Rola.Solta, Dentro(ponto), volta, 5 + 3 * _rng.NextDouble(), quando);
                    return;
                }
                if (s <= 1) { Saiu(anterior + (b - anterior) * s, quando); return; }
                anterior = b;
            }
            if (_forca - _a.FreioDaBola * (_t + _a.Passo - _inicioDaBola) < 8) _rola = Rola.Solta;
        }

        // Gol, ou reposição para o outro time: lateral onde saiu; na linha de fundo, sempre com o goleiro.
        void Saiu(Vetor onde, double quando)
        {
            bool fundo = onde.X <= 0.001 || onde.X >= _a.CampoX - 0.001;
            bool gol = fundo && Math.Abs(onde.Y - _a.CampoY / 2) <= _a.LarguraDoGol / 2;
            var autor = _tocou;
            if (_rola == Rola.Chute && !_afastando) { _p.ChutesPrevistos.Add((_previsto, gol)); if (gol) _p.Times[autor.Time].NoAlvo++; }
            else if (_rola == Rola.Passe) _p.PassesPrevistos.Add((_previsto, false));
            if (gol)
            {
                int marcou = onde.X > _a.CampoX / 2 ? 0 : 1;
                _p.Times[marcou].Gols++;
                Anotar(autor.Time == marcou ? Lance.Gol : Lance.GolContra, autor, null, _decisaoDoToque, quando);
                DarSaida(1 - marcou);
                return;
            }
            Anotar(Lance.ParaFora, autor, null, _decisaoDoToque, quando);
            int time = fundo ? (onde.X < _a.CampoX / 2 ? 0 : 1) : 1 - autor.Time;
            var lugar = fundo ? _av.GolDe(time) + new Vetor(Avaliador.Frente(time) * 2, 0) : Dentro(onde);
            Soltar(Rola.Reposicao, lugar, new Vetor(1, 0), 0, quando);
            _timeDaReposicao = time;
        }

        void DarSaida(int time)
        {
            foreach (var j in _j)
            {
                var v = Vaga(j, new Vetor(_a.CampoX / 2, _a.CampoY / 2));
                // Todos no próprio campo, a 3 metros do meio, como no futsal.
                v = j.Time == 0 ? new Vetor(Math.Min(v.X, _a.CampoX / 2 - 3), v.Y) : new Vetor(Math.Max(v.X, _a.CampoX / 2 + 3), v.Y);
                j.Corpo.Posicao = j.Destino = v;
                j.Corpo.Velocidade = new Vetor(0, 0);
                j.ParadoAte = j.SemTocarAte = j.CorreAte = j.DescansaAte = 0;
                j.SemDevolucao = false;
            }
            var dono = _j[time * 5 + 4];
            dono.Corpo.Posicao = dono.Destino = new Vetor(_a.CampoX / 2, _a.CampoY / 2);
            _semDonoDesde = _t;
            _timeDaReposicao = time;
            Dominar(dono, _t);
            Anotar(Lance.Saida, dono, null, -1);
            _corte = true;
        }

        // ---------- Registro ----------

        void Anotar(Lance l, Jogador j, Jogador outro, int decisao, double quando = -1, double cos = 0)
            => _p.Eventos.Add(new Evento { Tempo = quando < 0 ? _t : quando, Lance = l, Jogador = j.Id, Outro = outro?.Id ?? -1, Decisao = decisao, Cos = cos });

        void Fotografar()
        {
            var f = new Foto { Tempo = _t, Bola = BolaAgora, Jogadores = new Vetor[10], Dono = _dono?.Id ?? -1, Corte = _corte, Razoes = new Razao[10] };
            for (int i = 0; i < 10; i++)
            {
                var j = _j[i];
                f.Jogadores[i] = j.Corpo.Posicao;
                f.Razoes[i] = new Razao { Motivo = j.Motivo, Quem = j.Quem, Destino = j.Destino, Vaga = Vaga(j, BolaAgora), Parado = Math.Max(0, j.ParadoAte - _t), Notas = j.Motivo == Motivo.Desmarca ? j.Notas : null };
            }
            _corte = false;
            _p.Fotos.Add(f);
        }
    }
}

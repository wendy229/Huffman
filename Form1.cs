using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace compresserDecompresserHuffman
{
    public partial class Form1 : Form
    {

        public static class HuffmanCompression
        {
            // Nœud de l'arbre Huffman
            class Noeud
            {
                public byte? Valeur; // null si pas feuille
                public int Frequence;
                public Noeud Gauche;
                public Noeud Droite;
                public bool EstFeuille => Valeur.HasValue;
            }

            // Compresser un fichier
            public static void Compresser(string sourceFile, string destinationFile, Action<int> progressCallback)
            {
                if (!File.Exists(sourceFile)) // verifie si le fichier existe
                    throw new FileNotFoundException(); // empeche un crash

                byte[] data = File.ReadAllBytes(sourceFile); // lit l;integralite du fichier en un tableau d'octect
                Dictionary<byte, int> freqs = new Dictionary<byte, int>(); //creer un dictionnaire de caractere et de frequence
                for (int i = 0; i < data.Length; i++)
                {
                    if (!freqs.ContainsKey(data[i])) freqs[data[i]] = 0;
                    freqs[data[i]]++;
                    if (i % 1000 == 0) progressCallback?.Invoke((int)((i / (double)data.Length) * 20));
                }

                Noeud racine = ConstruireArbre(freqs); // appelle la foction qui creer l'algorithme de huffman
                Dictionary<byte, string> codes = new Dictionary<byte, string>();
                GenererCodes(racine, "", codes);

                using (var bw = new BinaryWriter(File.Open(destinationFile, FileMode.Create)))
                {
                    bw.Write(freqs.Count);
                    foreach (var kv in freqs)
                    {
                        bw.Write(kv.Key);
                        bw.Write(kv.Value);
                    }

                    byte buffer = 0;
                    int bitCount = 0;

                    for (int i = 0; i < data.Length; i++) // recupere le code binaire du caractere courant
                    {
                        string code = codes[data[i]];
                        foreach (char bit in code)
                        {
                            buffer <<= 1;
                            if (bit == '1') buffer |= 1;
                            bitCount++;
                            if (bitCount == 8)
                            {
                                bw.Write(buffer);
                                buffer = 0;
                                bitCount = 0;
                            }
                        }

                        if (i % 1000 == 0) progressCallback?.Invoke(20 + (int)((i / (double)data.Length) * 70));
                    }

                    if (bitCount > 0)
                    {
                        buffer <<= (8 - bitCount);
                        bw.Write(buffer);
                    }

                    byte pad = (byte)(bitCount == 0 ? 0 : 8 - bitCount);
                    bw.Write(pad);
                }

                progressCallback?.Invoke(100);
            }


            // Décompresser un fichier
            public static void Decompresser(string sourceFile, string destinationFile, Action<int> progressCallback)
            {
                if (!File.Exists(sourceFile))
                    throw new FileNotFoundException("Fichier source introuvable : " + sourceFile);

                using (var br = new BinaryReader(File.Open(sourceFile, FileMode.Open)))
                {
                    int count = br.ReadInt32();
                    Dictionary<byte, int> freqs = new Dictionary<byte, int>();
                    for (int i = 0; i < count; i++)
                    {
                        byte b = br.ReadByte();
                        int f = br.ReadInt32();
                        freqs[b] = f;
                    }

                    Noeud racine = ConstruireArbre(freqs);

                    byte pad = br.ReadByte();

                    List<byte> dataCompressed = new List<byte>();
                    while (br.BaseStream.Position != br.BaseStream.Length)
                        dataCompressed.Add(br.ReadByte());

                    string bitString = "";
                    for (int i = 0; i < dataCompressed.Count; i++)
                    {
                        bitString += Convert.ToString(dataCompressed[i], 2).PadLeft(8, '0');

                        if (i % 1000 == 0)
                            progressCallback?.Invoke((int)((i / (double)dataCompressed.Count) * 50));
                    }
                    bitString = bitString.Substring(0, bitString.Length - pad);

                    List<byte> result = new List<byte>();
                    Noeud courant = racine;
                    for (int i = 0; i < bitString.Length; i++)
                    {
                        courant = (bitString[i] == '0') ? courant.Gauche : courant.Droite;
                        if (courant.EstFeuille)
                        {
                            result.Add(courant.Valeur.Value);
                            courant = racine;
                        }

                        if (i % 1000 == 0)
                            progressCallback?.Invoke(50 + (int)((i / (double)bitString.Length) * 50));
                    }

                    File.WriteAllBytes(destinationFile, result.ToArray());
                    progressCallback?.Invoke(100);
                }
            }


            // Construire l'arbre de Huffman
            static Noeud ConstruireArbre(Dictionary<byte, int> freqs)
            {
                var queue = new List<Noeud>();
                foreach (var kv in freqs)
                    queue.Add(new Noeud { Valeur = kv.Key, Frequence = kv.Value });

                while (queue.Count > 1)
                {
                    queue = queue.OrderBy(n => n.Frequence).ToList();
                    Noeud gauche = queue[0];
                    Noeud droite = queue[1];
                    queue.RemoveRange(0, 2);

                    Noeud parent = new Noeud
                    {
                        Gauche = gauche,
                        Droite = droite,
                        Frequence = gauche.Frequence + droite.Frequence
                    };
                    queue.Add(parent);
                }
                return queue[0];
            }

            // Générer les codes
            static void GenererCodes(Noeud node, string prefix, Dictionary<byte, string> codes)
            {
                if (node.EstFeuille)
                {
                    codes[node.Valeur.Value] = prefix;
                }
                else
                {
                    if (node.Gauche != null)
                        GenererCodes(node.Gauche, prefix + "0", codes);
                    if (node.Droite != null)
                        GenererCodes(node.Droite, prefix + "1", codes);
                }
            }
        }

        public Form1()
        {
            InitializeComponent();
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            treeView1.Nodes.Clear();

            // Associer l'ImageList
            treeView1.ImageList = imageList1;

            // Ajouter les lecteurs
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                TreeNode driveNode = new TreeNode(drive.Name);
                driveNode.Tag = drive.Name;
                driveNode.ImageKey = "Lecteur";
                driveNode.SelectedImageKey = "Lecteur";

                // Faux enfant pour afficher le + 
                driveNode.Nodes.Add("...");

                treeView1.Nodes.Add(driveNode);
            }

            treeView1.BeforeExpand += TreeView1_BeforeExpand;
            treeView1.AfterSelect += treeView1_AfterSelect;
        }

        // Charger dossiers et fichiers à la demande
        private void TreeView1_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "...")
            {
                e.Node.Nodes.Clear();
                string path = e.Node.Tag.ToString();

                // Ajouter les dossiers
                try
                {
                    foreach (var dir in Directory.GetDirectories(path))
                    {
                        TreeNode dirNode = new TreeNode(Path.GetFileName(dir));
                        dirNode.Tag = dir;
                        dirNode.ImageKey = "Dossier";
                        dirNode.SelectedImageKey = "Dossier";

                        // Faux enfant pour futur développement
                        dirNode.Nodes.Add("...");

                        e.Node.Nodes.Add(dirNode);
                    }
                }
                catch { } // Ignorer accès refusé

                // Ajouter les fichiers
                try
                {
                    foreach (var file in Directory.GetFiles(path))
                    {
                        TreeNode fileNode = new TreeNode(Path.GetFileName(file));
                        fileNode.Tag = file;
                        fileNode.ImageKey = "Fichier";
                        fileNode.SelectedImageKey = "Fichier";

                        e.Node.Nodes.Add(fileNode);
                    }
                }
                catch { } // Ignorer accès refusé
            }
        }

        private void button1_Click(object sender, EventArgs e) // Compression
        {
            
        }

        private void button2_Click(object sender, EventArgs e) // Décompression
        {
            
        }

        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {
            // Remplit textBox1 avec le chemin complet de l'élément sélectionné
            textBox1.Text = e.Node.Tag.ToString();
        }

        private async void button1_Click_1(object sender, EventArgs e)
        {
            radioButton1.Checked = true;

            string sourcePath = textBox1.Text;
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                MessageBox.Show("Sélectionnez un fichier valide !");
                return;
            }

            string destPath = Path.ChangeExtension(sourcePath, ".ATG");

            try
            {
                progressBar1.Value = 0;
                progressBar1.Maximum = 100;

                await Task.Run(() =>
                {
                    HuffmanCompression.Compresser(sourcePath, destPath, percent =>
                    {
                        progressBar1.Invoke(new Action(() => progressBar1.Value = percent));
                    });
                });

                MessageBox.Show("Compression terminée : " + destPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }


        private async void button2_Click_1(object sender, EventArgs e)
        {
            radioButton2.Checked = true; // coche le radiobutton Décompression automatiquement

            string sourcePath = textBox1.Text;
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                MessageBox.Show("Sélectionnez un fichier valide !");
                return;
            }

            string destPath = Path.Combine(
                Path.GetDirectoryName(sourcePath),
                Path.GetFileNameWithoutExtension(sourcePath));

            try
            {
                progressBar1.Value = 0;
                progressBar1.Maximum = 100;

                await Task.Run(() =>
                {
                    HuffmanCompression.Decompresser(sourcePath, destPath, percent =>
                    {
                        progressBar1.Invoke(new Action(() => progressBar1.Value = percent));
                    });
                });

                MessageBox.Show("Décompression terminée : " + destPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }

    }
}

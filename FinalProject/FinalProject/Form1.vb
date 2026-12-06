Imports System.IO.Ports

Public Class Form1

    Private updating As Boolean = False

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        With SerialPort1
            .PortName = "COM5"
            .BaudRate = 9600
            .DataBits = 8
            .Parity = Parity.None
            .StopBits = StopBits.One
            .DtrEnable = True
            .RtsEnable = True
        End With

        Try
            If Not SerialPort1.IsOpen Then
                SerialPort1.Open()
            End If
        Catch ex As Exception
            MessageBox.Show("Could not open serial port: " & ex.Message,
                            "Connection error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        RadioButton1.Checked = True   ' Full step by default
        RadioButton6.Checked = True   ' Clockwise by default
    End Sub

    ' Returns (divisor sent to PIC, steps per full revolution)
    Private Function GetResolution() As (Divisor As Integer, StepsPerRev As Integer)
        If RadioButton1.Checked Then Return (1, 200)    ' Full step
        If RadioButton2.Checked Then Return (2, 400)    ' Half step
        If RadioButton3.Checked Then Return (4, 800)    ' Quarter
        If RadioButton4.Checked Then Return (8, 1600)   ' Eighth
        If RadioButton5.Checked Then Return (16, 3200)  ' Sixteenth
        Return (0, 0)
    End Function

    Private Sub CheckBox1_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBox1.CheckedChanged
        If updating Then Return

        If Not SerialPort1.IsOpen Then
            MessageBox.Show("Serial port is not open.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            ResetCheckbox()
            Return
        End If

        ' Enable unchecked: turn the driver off
        If Not CheckBox1.Checked Then
            SerialPort1.Write("1,50,1,0,0,0" & vbLf)
            Return
        End If

        ' Enable checked: validate inputs and send
        Dim freq As Integer
        Dim duty As Integer
        Dim degree As Double

        If Not Integer.TryParse(TextBox1.Text, freq) OrElse freq < 1 OrElse freq > 5000 Then
            MessageBox.Show("Frequency must be 1 to 5000 Hz.", "Input error")
            ResetCheckbox() : Return
        End If

        If Not Integer.TryParse(TextBox2.Text, duty) OrElse duty < 1 OrElse duty > 99 Then
            MessageBox.Show("Duty cycle must be 1 to 99 %.", "Input error")
            ResetCheckbox() : Return
        End If

        If Not Double.TryParse(TextBox3.Text, degree) OrElse degree <= 0 OrElse degree > 36000 Then
            MessageBox.Show("Degree must be greater than 0 (max 36000).", "Input error")
            ResetCheckbox() : Return
        End If

        Dim res = GetResolution()
        If res.Divisor = 0 Then
            MessageBox.Show("Select a resolution.", "Input error")
            ResetCheckbox() : Return
        End If

        Dim dirValue As Integer = If(RadioButton6.Checked, 1, 0)   ' 1 = Clockwise
        Dim steps As Integer = CInt(Math.Round(degree / 360.0 * res.StepsPerRev))

        If steps < 1 Then
            MessageBox.Show("That angle is smaller than one step at this resolution.", "Input error")
            ResetCheckbox() : Return
        End If

        ' frequency,duty,resolution,steps,direction,enable
        Dim cmd As String = $"{freq},{duty},{res.Divisor},{steps},{dirValue},1"

        Try
            SerialPort1.Write(cmd & vbLf)
        Catch ex As Exception
            MessageBox.Show("Send failed: " & ex.Message, "Connection error")
            ResetCheckbox()
        End Try
    End Sub

    Private Sub ResetCheckbox()

        updating = True
        CheckBox1.Checked = False
        updating = False
    End Sub

    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        Try
            If SerialPort1.IsOpen Then
                SerialPort1.Write("1,50,1,0,0,0" & vbLf)   ' disable driver
                SerialPort1.Close()
            End If
        Catch
        End Try
    End Sub

End Class
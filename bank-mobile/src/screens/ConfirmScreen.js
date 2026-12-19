import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';
import { checkQr, payQr } from '../api';
import { Button, Header } from '../components';
import { styles } from '../styles';

// Shows the payment data from the scanned QR code (checked by the bank) and pays after confirmation.
export default function ConfirmScreen({ token, qrText, onPaid, onCancel }) {
  const [payment, setPayment] = useState(null);
  const [error, setError] = useState('');
  const [paying, setPaying] = useState(false);

  useEffect(() => {
    checkQr(token, qrText).then(setPayment).catch((e) => setError(e.message));
  }, [token, qrText]);

  async function pay() {
    setPaying(true);
    try {
      onPaid(await payQr(token, qrText));
    } catch (e) {
      setError(e.message);
      setPaying(false);
    }
  }

  return (
    <View style={styles.screen}>
      <Header title="Confirm payment" />
      <View style={styles.content}>
        <View style={styles.card}>
          {!payment && !error && <Text style={styles.muted}>Checking the QR code...</Text>}
          {error ? <Text style={styles.error}>{error}</Text> : null}

          {payment && (
            <>
              <Text style={styles.label}>Pay to</Text>
              <Text style={styles.value}>{payment.payeeName}</Text>
              <Text style={styles.label}>Account</Text>
              <Text style={styles.value}>{payment.payeeAccount}</Text>
              {payment.purpose ? (
                <>
                  <Text style={styles.label}>Purpose</Text>
                  <Text style={styles.value}>{payment.purpose}</Text>
                </>
              ) : null}
              <Text style={styles.amount}>{payment.amountRsd.toFixed(2)} RSD</Text>
              <Button title={paying ? 'Paying...' : 'Pay'} onPress={pay} disabled={paying} />
            </>
          )}
          <Button title="Cancel" onPress={onCancel} disabled={paying} secondary />
        </View>
      </View>
    </View>
  );
}

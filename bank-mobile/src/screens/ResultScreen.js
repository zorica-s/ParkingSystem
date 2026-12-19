import { Text, View } from 'react-native';
import { Button, Header } from '../components';
import { styles } from '../styles';

// Result of the payment from the bank (success, or the reason why it failed).
export default function ResultScreen({ result, onBack }) {
  return (
    <View style={styles.screen}>
      <Header title="Payment" />
      <View style={styles.content}>
        <View style={styles.card}>
          <Text style={result.success ? styles.success : styles.error}>{result.message}</Text>
          {result.success && (
            <Text style={styles.muted}>The shop page will show the result in a few seconds.</Text>
          )}
          <Button title="Back to account" onPress={onBack} />
        </View>
      </View>
    </View>
  );
}
